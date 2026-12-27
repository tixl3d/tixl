#nullable enable
using Lib.Utils;

namespace Lib.geometry.modify;

/// <summary>
/// Welds points that lie within a tolerance into one point and remaps the vertices of polygons and curves to it, e.g. to
/// join the duplicated positions of an imported mesh. The merged point keeps the position and the attribute values of the
/// first point of its group, so welding curve points with different handles changes the curves; points that end up without
/// a vertex are dropped. Primitive topology, parts and the vertex, primitive and part attributes are left unchanged.
/// A float selection (by default the flowing Selection, if any) scales the tolerance: two points merge within the tolerance
/// times the smaller of their weights, and points weighted 0 or less are kept as they are.
///
/// Vertices are welded within each part only. The chunks of a [VoronoiFracture] meet at coincident positions along their
/// cut boundaries; welding across parts would fuse them into one mesh with shared non-manifold edges. A point that is used
/// by vertices of different parts is left untouched. Turn Keep Parts Separate off to weld across the whole geometry.
///
/// The position-level counterpart of Blender's merge by distance. [GeometryToMesh] emits one vertex per face corner, so a
/// compiled mesh can still contain duplicate vertices even when its points are welded; its Merge Duplicate Vertices option
/// removes those.
/// </summary>
[Guid("12492a88-9e16-49a4-84c7-75ab11bb7bd4")]
internal sealed class MergeVertices : Instance<MergeVertices>, IStatusProvider, ICustomDropdownHolder
{
    private const int NoPartScope = -1;
    private const int UnsetScope = -2;
    private const int MixedScope = -3;

    [Output(Guid = "0fe84b04-eacd-4e51-8932-bc673e86d07e")]
    public readonly Slot<Geometry?> Result = new();

    public MergeVertices()
    {
        Result.UpdateAction = Update;
    }

    private void Update(EvaluationContext context)
    {
        var source = Geometry.GetValue(context);
        var tolerance = MathF.Max(Tolerance.GetValue(context), 0);
        var keepPartsSeparate = KeepPartsSeparate.GetValue(context);
        var selectionName = GeometryAttributeChoices.ToSelectionValue(Selection.GetValue(context) ?? string.Empty);
        _lastSource = source;
        _statusLevel = IStatusProvider.StatusLevel.Success;
        if (source == null || source.PointCount < 2)
        {
            _statusMessage = string.Empty;
            Result.Value = source;
            return;
        }

        // Without a name the flowing Selection applies when there is one; <All> ignores any selection
        var ignoresSelection = GeometryAttributeChoices.IsAll(selectionName);
        var isNamed = !ignoresSelection && !string.IsNullOrWhiteSpace(selectionName);
        var hasSelection = !ignoresSelection && TryCollectPointWeights(source, isNamed ? selectionName : GeometryAttributeNames.Selection);
        if (isNamed && !hasSelection)
        {
            _statusLevel = IStatusProvider.StatusLevel.Warning;
            _statusMessage = $"No float attribute '{selectionName}' on points, vertices, primitives or parts; nothing is merged.";
            Result.Value = source;
            return;
        }

        var removedPoints = Weld(source, tolerance, hasSelection, keepPartsSeparate);
        if (removedPoints == 0)
        {
            _statusMessage = hasSelection ? "No selected points to merge within the tolerance." : "No points to merge within the tolerance.";
            Result.Value = source;
            return;
        }

        _statusMessage = $"Merged {removedPoints:N0} of {source.PointCount:N0} points.";
        Result.Value = _output;
    }

    /// <summary>Groups the points within the tolerance and writes the welded geometry into <see cref="_output"/>.</summary>
    /// <returns>How many points were removed.</returns>
    private int Weld(Geometry source, float tolerance, bool hasSelection, bool keepPartsSeparate)
    {
        var positions = source.Positions;
        var pointCount = positions.Length;
        EnsureLength(ref _representative, pointCount);
        EnsureLength(ref _nextPointInCell, pointCount);
        EnsureLength(ref _hasVertices, pointCount);
        EnsureLength(ref _outputIndex, pointCount);
        CollectPointScopes(source, keepPartsSeparate);

        // Cells must span the largest pair radius; weights above 1 widen the tolerance rather than being clamped
        var maxWeight = 1f;
        if (hasSelection)
        {
            maxWeight = 0;
            for (var point = 0; point < pointCount; point++)
                maxWeight = MathF.Max(maxWeight, _pointWeights[point]);

            if (maxWeight <= 0)
                return 0;
        }

        // A point joins the nearest already kept point within reach; the grid looks one cell further in each direction
        var cellSize = MathF.Max(tolerance * maxWeight, 1e-6f);
        var inverseCellSize = 1f / cellSize;
        _cellHeads.Clear();

        var removedPoints = 0;
        for (var point = 0; point < pointCount; point++)
        {
            var weight = hasSelection ? _pointWeights[point] : 1f;

            // Unselected points stay out of the grid, so they neither merge nor attract selected neighbours.
            // A point shared by several parts is left untouched as well: merging it would link the parts.
            if (weight <= 0 || _pointScope[point] == MixedScope)
            {
                _representative[point] = point;
                continue;
            }

            var position = positions[point];
            var cellX = (long)MathF.Floor(position.X * inverseCellSize);
            var cellY = (long)MathF.Floor(position.Y * inverseCellSize);
            var cellZ = (long)MathF.Floor(position.Z * inverseCellSize);

            var nearest = -1;
            var nearestDistanceSq = float.MaxValue;
            for (var offsetX = -1; offsetX <= 1; offsetX++)
            {
                for (var offsetY = -1; offsetY <= 1; offsetY++)
                {
                    for (var offsetZ = -1; offsetZ <= 1; offsetZ++)
                    {
                        if (!_cellHeads.TryGetValue(CellKey(cellX + offsetX, cellY + offsetY, cellZ + offsetZ), out var candidate))
                            continue;

                        while (candidate >= 0)
                        {
                            if (_pointScope[candidate] != _pointScope[point])
                            {
                                candidate = _nextPointInCell[candidate];
                                continue;
                            }

                            var distanceSq = Vector3.DistanceSquared(positions[candidate], position);
                            var reach = tolerance * (hasSelection ? MathF.Min(weight, _pointWeights[candidate]) : 1f);
                            if (distanceSq <= reach * reach && distanceSq <= nearestDistanceSq)
                            {
                                nearestDistanceSq = distanceSq;
                                nearest = candidate;
                            }

                            candidate = _nextPointInCell[candidate];
                        }
                    }
                }
            }

            if (nearest >= 0)
            {
                _representative[point] = nearest;
                removedPoints++;
                continue;
            }

            _representative[point] = point;
            var key = CellKey(cellX, cellY, cellZ);
            _nextPointInCell[point] = _cellHeads.GetValueOrDefault(key, -1);
            _cellHeads[key] = point;
        }

        if (removedPoints == 0)
            return 0;

        // Only points that a vertex still references survive; the rest are the welded duplicates
        Array.Clear(_hasVertices, 0, pointCount);
        var vertexPoints = source.VertexPoints;
        for (var vertex = 0; vertex < vertexPoints.Length; vertex++)
            _hasVertices[_representative[vertexPoints[vertex]]] = true;

        var outputPointCount = 0;
        for (var point = 0; point < pointCount; point++)
            _outputIndex[point] = _hasVertices[point] ? outputPointCount++ : -1;

        var primitiveCount = source.PrimitiveCount;
        var vertexCount = vertexPoints.Length;
        _output.Resize(outputPointCount, primitiveCount, vertexCount);
        Array.Copy(source.PrimitiveVertexOffsets, _output.PrimitiveVertexOffsets, primitiveCount + 1);
        Array.Copy(source.PrimitiveKind, _output.PrimitiveKind, primitiveCount);
        Array.Copy(source.PrimitiveClosed, _output.PrimitiveClosed, primitiveCount);
        _output.Parts = source.Parts;

        for (var vertex = 0; vertex < vertexCount; vertex++)
            _output.VertexPoints[vertex] = _outputIndex[_representative[vertexPoints[vertex]]];

        for (var point = 0; point < pointCount; point++)
        {
            if (_hasVertices[point])
                _output.Positions[_outputIndex[point]] = positions[point];
        }

        // Point values follow their group's first point; domains whose element counts are unchanged are shared
        _pointBlend.Clear();
        for (var point = 0; point < pointCount; point++)
        {
            if (_hasVertices[point])
                _pointBlend.AddCopy(point);
        }

        _output.Attributes.Clear();
        _pointBlend.Apply(source.Attributes, _output.Attributes, AttributeDomain.Point);
        for (var index = 0; index < source.Attributes.Count; index++)
        {
            var attribute = source.Attributes[index];
            if (attribute.Domain is AttributeDomain.Vertex or AttributeDomain.Primitive or AttributeDomain.Part)
                _output.Attributes.Add(attribute);
        }

        _output.InvalidateTopologyCaches();
        return removedPoints;
    }

    /// <summary>
    /// Marks the part each point belongs to. Points that vertices of more than one part use are marked
    /// <see cref="MixedScope"/> and never merged; with parts off every point shares one implicit scope.
    /// </summary>
    private void CollectPointScopes(Geometry source, bool keepPartsSeparate)
    {
        var pointCount = source.PointCount;
        EnsureLength(ref _pointScope, pointCount);
        if (!keepPartsSeparate)
        {
            Array.Fill(_pointScope, 0, 0, pointCount);
            return;
        }

        var vertexPoints = source.VertexPoints;
        var vertexCount = vertexPoints.Length;
        EnsureLength(ref _vertexScope, vertexCount);
        Array.Fill(_vertexScope, NoPartScope, 0, vertexCount);

        var parts = source.Parts;
        var primitiveOffsets = source.PrimitiveVertexOffsets;
        for (var partIndex = 0; partIndex < parts.Length; partIndex++)
        {
            var part = parts[partIndex];
            var primitiveEnd = Math.Min(part.PrimitiveStart + part.PrimitiveCount, source.PrimitiveCount);
            for (var primitive = Math.Max(part.PrimitiveStart, 0); primitive < primitiveEnd; primitive++)
            {
                var vertexStart = primitiveOffsets[primitive];
                var vertexEnd = primitiveOffsets[primitive + 1];
                for (var vertex = vertexStart; vertex < vertexEnd; vertex++)
                    _vertexScope[vertex] = partIndex;
            }
        }

        Array.Fill(_pointScope, UnsetScope, 0, pointCount);
        for (var vertex = 0; vertex < vertexCount; vertex++)
        {
            var point = vertexPoints[vertex];
            var scope = _vertexScope[vertex];
            var existing = _pointScope[point];
            if (existing == UnsetScope)
                _pointScope[point] = scope;
            else if (existing != scope)
                _pointScope[point] = MixedScope;
        }
    }

    /** Hash of a grid cell; a collision only adds distance checks to the candidates it shares a bucket with. */
    private static long CellKey(long x, long y, long z)
    {
        unchecked
        {
            return (x * 73856093L) ^ (y * 19349663L) ^ (z * 83492791L);
        }
    }

    private static void EnsureLength<T>(ref T[] array, int length)
    {
        if (array.Length < length)
            array = new T[length];
    }

    private bool TryCollectPointWeights(Geometry geometry, string name)
    {
        EnsureLength(ref _pointWeights, geometry.PointCount);
        return geometry.TryGetPointWeights(name, _pointWeights);
    }

    public IStatusProvider.StatusLevel GetStatusLevel() => _statusLevel;

    public string GetStatusMessage() => _statusMessage;

    #region ICustomDropdownHolder - the float attributes of the last input as selections
    string ICustomDropdownHolder.GetValueForInput(Guid inputId) => GeometryAttributeChoices.GetSelectionDisplayValue(Selection.GetCurrentValue(), _lastSource);

    IEnumerable<string> ICustomDropdownHolder.GetOptionsForInput(Guid inputId) => GeometryAttributeChoices.GetSelectionOptions(_lastSource);

    void ICustomDropdownHolder.HandleResultForInput(Guid inputId, string? selected, bool isAListItem)
    {
        if (inputId == Selection.Input.InputDefinition.Id && selected != null)
            Selection.SetTypedInputValue(GeometryAttributeChoices.ToSelectionValue(selected));
    }
    #endregion

    private Geometry? _lastSource;
    private string _statusMessage = string.Empty;
    private IStatusProvider.StatusLevel _statusLevel = IStatusProvider.StatusLevel.Success;

    /** Per point: its selection weight, read only when a selection applies. */
    private float[] _pointWeights = [];

    /** Per vertex: the index of the part its primitive belongs to, or NoPartScope. */
    private int[] _vertexScope = [];

    /** Per point: its part, MixedScope if several parts use it, UnsetScope before it is collected. */
    private int[] _pointScope = [];

    /** Per point: the point it was merged into, or itself. */
    private int[] _representative = [];

    /** Per point: the next kept point in the same grid cell, or -1. */
    private int[] _nextPointInCell = [];

    /** Per point: whether a vertex still references its group. */
    private bool[] _hasVertices = [];

    /** Per kept point: its index in the output, -1 for the others. */
    private int[] _outputIndex = [];

    private readonly Dictionary<long, int> _cellHeads = [];
    private readonly GeometryAttributeBlend _pointBlend = new();
    private readonly Geometry _output = new();

    [Input(Guid = "81b960fa-f826-481c-9b1e-40fb34fc6e62")]
    public readonly InputSlot<Geometry> Geometry = new();

    [Input(Guid = "00348b5b-f0dc-40aa-a8f2-1b0c6d03be99")]
    public readonly InputSlot<float> Tolerance = new();

    [Input(Guid = "acac7f65-8ef8-447c-8176-777c6f43011f")]
    public readonly InputSlot<string> Selection = new();

    [Input(Guid = "3464b4dd-4960-4a11-866e-a00c9735ecd7")]
    public readonly InputSlot<bool> KeepPartsSeparate = new(true);
}
