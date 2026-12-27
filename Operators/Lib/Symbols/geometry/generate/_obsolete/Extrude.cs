#nullable enable
using Lib.Utils;
using T3.Core.Utils;

namespace Lib.geometry.generate._obsolete;

/// <summary>
/// Extrudes the closed curves of a Geometry straight along Z into a solid: front and back caps stay N-gons and the
/// walls stay quads. In contrast to [ExtrudeCurves] it does not fill, resolve overlaps, bevel or triangulate, so the
/// outline of a cap remains a single polygon and the walls remain quads for further modelling. Nested contours become
/// holes by splicing each one into its parent at the closest pair of points, like a keyhole: the cap is one N-gon with
/// a zero-width slit, and the two bridge edges carry the IsBridge attribute and get no wall. Contours are oriented by
/// nesting (outlines counter-clockwise, holes clockwise); overlapping contours are not resolved. Only closed curves
/// form the outline; open curves and polygons are ignored. A selection limits which curves are extruded; the others
/// stay curves of their part.
///
/// Point and vertex attributes of the curves are interpolated onto the cap and wall points, each face takes the
/// primitive attributes of the curve its first corner comes from, and part attributes follow the parts.
/// </summary>
[Guid("29b77355-3eb3-4d56-a75d-6d129c2e684e")]
internal sealed class Extrude : Instance<Extrude>, IStatusProvider, ICustomDropdownHolder
{
    /// <summary>A closed outline and whether each edge of it is an artificial bridge rather than contour.</summary>
    private sealed class Contour
    {
        public readonly List<Vector3> Points = [];
        public readonly List<bool> IsBridgeEdge = [];

        public void Clear()
        {
            Points.Clear();
            IsBridgeEdge.Clear();
        }

        public void SetFrom(List<Vector3> loop)
        {
            Points.AddRange(loop);
            IsBridgeEdge.EnsureCapacity(loop.Count);
            for (var index = 0; index < loop.Count; index++)
                IsBridgeEdge.Add(false);
        }
    }

    [Output(Guid = "2cadce4a-3e9d-4764-9d12-f078fe8f46d1")]
    public readonly Slot<Geometry?> Result = new();

    public Extrude()
    {
        Result.UpdateAction = Update;
    }

    private void Update(EvaluationContext context)
    {
        var source = Curves.GetValue(context);
        var depth = MathF.Max(Depth.GetValue(context), 0);
        var tolerance = MathF.Max(Tolerance.GetValue(context), 1e-5f);
        var segments = Math.Clamp(Segments.GetValue(context), 1, 64);
        var gainAndBias = GainAndBias.GetValue(context);
        var front = Front.GetValue(context);
        var back = Back.GetValue(context);
        var sides = Sides.GetValue(context);
        var selectionName = GeometryAttributeChoices.ToSelectionValue(Selection.GetValue(context) ?? string.Empty);
        _lastSource = source;
        _statusMessage = string.Empty;

        if (source == null || source.PrimitiveCount == 0)
        {
            Result.Value = null;
            return;
        }

        _selection.Collect(source, AttributeDomain.Primitive, selectionName);
        if (_selection.MissingName.Length > 0)
            _statusMessage = $"No float attribute '{_selection.MissingName}'; nothing is extruded.";

        Build(source, depth, tolerance, front, back, sides, segments, gainAndBias);
        if (_output.PrimitiveCount == 0)
        {
            _statusMessage = ExtrusionStatus.DescribeEmptyResult(source, front, back, sides, _selection);
            Result.Value = null;
            return;
        }

        Result.Value = _output;
    }

    private void Build(Geometry source, float depth, float tolerance, bool front, bool back, bool sides,
                       int segments, Vector2 gainAndBias)
    {
        _positions.Clear();
        _corners.Clear();
        _faceOffsets.Clear();
        _faceOffsets.Add(0);
        _normals.Clear();
        _isSide.Clear();
        _keptCurves.Clear();
        _keptHandles.Clear();
        _parts.Clear();
        _partAttributes.Clear();
        _bridgeEdgePointPairs.Clear();
        _samples.Clear();
        _pointSamples.Clear();

        var hasWalls = sides && depth > WallDepthEpsilon;
        var curveViews = source.Curves;
        var hasParts = source.Parts.Length > 0;
        var partCount = hasParts ? source.Parts.Length : 1;
        for (var partIndex = 0; partIndex < partCount; partIndex++)
        {
            var primitiveStart = hasParts ? source.Parts[partIndex].PrimitiveStart : 0;
            var primitiveEnd = hasParts ? primitiveStart + source.Parts[partIndex].PrimitiveCount : source.PrimitiveCount;
            CollectLoops(source, curveViews, primitiveStart, primitiveEnd, tolerance);
            OrientLoops();
            FindParents();
            var partStart = _faceOffsets.Count - 1;
            for (var loopIndex = 0; loopIndex < _loops.Count; loopIndex++)
            {
                if (_parents[loopIndex] >= 0)
                    continue;

                var contour = BuildContour(loopIndex);
                AddContour(contour, depth, front, back, hasWalls, segments, gainAndBias);
                ReturnContour(contour);
            }

            AddUnselectedCurves(source, curveViews, primitiveStart, primitiveEnd);
            if (_faceOffsets.Count - 1 == partStart)
                continue;

            var pivot = hasParts ? source.Parts[partIndex].Pivot : Vector3.Zero;
            var id = hasParts ? source.Parts[partIndex].Id : 0;
            var seed = hasParts ? source.Parts[partIndex].SeedIndex : 0;
            _parts.Add(new PrimitivePart(partStart, _faceOffsets.Count - 1 - partStart, pivot, id, seed));
            _partAttributes.AddCopy(partIndex);
        }

        WriteOutput(source);
    }

    /// <summary>Copies the part's curves that aren't extruded behind its faces, with their handles.</summary>
    private void AddUnselectedCurves(Geometry source, Geometry.CurveEnumerable curveViews, int primitiveStart, int primitiveEnd)
    {
        for (var primitive = primitiveStart; primitive < primitiveEnd; primitive++)
        {
            if (source.PrimitiveKind[primitive] != PrimitiveKinds.Curve || _selection.IsSelected(primitive))
                continue;

            var curve = curveViews[primitive];
            for (var index = 0; index < curve.VertexCount; index++)
            {
                var position = curve.GetPosition(index);
                var vertex = curve.VertexStart + index;
                _keptHandles.Add((_positions.Count, curve.GetHandleInPosition(index) - position, curve.GetHandleOutPosition(index) - position));
                AddCorner(_positions.Count, Vector3.Zero);
                _positions.Add(position);
                _pointSamples.Add(_samples.Add(vertex, vertex, 0));
            }

            _keptCurves.Add((_faceOffsets.Count - 1, curve.IsClosed));
            _faceOffsets.Add(_corners.Count);
            _isSide.Add(0);
        }
    }

    /// <summary>Flattens the part's selected closed curves into loops, dropping duplicate and closing points.</summary>
    private void CollectLoops(Geometry source, Geometry.CurveEnumerable curveViews, int primitiveStart, int primitiveEnd, float tolerance)
    {
        _loops.Clear();
        _sampleByPosition.Clear();
        for (var primitive = primitiveStart; primitive < primitiveEnd; primitive++)
        {
            if (source.PrimitiveKind[primitive] != PrimitiveKinds.Curve || !source.PrimitiveClosed[primitive]
                || !_selection.IsSelected(primitive))
                continue;

            _scratch.Clear();
            _scratchSamples.Clear();
            _samples.Flatten(curveViews[primitive], tolerance, _scratch, _scratchSamples);
            if (_scratch.Count < 3)
                continue;

            // Positions are copied unchanged through orienting and splicing, so the cap points find their sample by position
            for (var index = 0; index < _scratch.Count; index++)
                _sampleByPosition.TryAdd(_scratch[index], _scratchSamples[index]);

            while (_loopPool.Count <= _loops.Count)
                _loopPool.Add([]);

            var loop = _loopPool[_loops.Count];
            loop.Clear();
            foreach (var point in _scratch)
            {
                if (loop.Count == 0 || Vector2.DistanceSquared(To2D(loop[^1]), To2D(point)) > DedupeDistanceSquared)
                    loop.Add(point);
            }

            if (loop.Count > 2 && Vector2.DistanceSquared(To2D(loop[0]), To2D(loop[^1])) < DedupeDistanceSquared)
                loop.RemoveAt(loop.Count - 1);

            if (loop.Count >= 3)
                _loops.Add(loop);
        }
    }

    /// <summary>
    /// Makes outlines counter-clockwise and holes clockwise from the nesting depth, so caps and walls face outwards
    /// whatever winding the input uses. Contours that merely overlap stay as they come.
    /// </summary>
    private void OrientLoops()
    {
        for (var index = 0; index < _loops.Count; index++)
        {
            var probe = To2D(_loops[index][0]);
            var depth = 0;
            for (var other = 0; other < _loops.Count; other++)
            {
                if (other != index && Contains(_loops[other], probe))
                    depth++;
            }

            var isCounterClockwise = SignedArea(_loops[index]) > 0;
            if (isCounterClockwise != (depth % 2 == 0))
                _loops[index].Reverse();
        }
    }

    /// <summary>Immediate containing contour per loop; -1 for the outermost ones.</summary>
    private void FindParents()
    {
        if (_parents.Length < _loops.Count)
            _parents = new int[_loops.Count];

        for (var loopIndex = 0; loopIndex < _loops.Count; loopIndex++)
        {
            var probe = To2D(_loops[loopIndex][0]);
            var parent = -1;
            var smallestArea = float.MaxValue;
            for (var candidate = 0; candidate < _loops.Count; candidate++)
            {
                if (candidate == loopIndex || !Contains(_loops[candidate], probe))
                    continue;

                var area = MathF.Abs(SignedArea(_loops[candidate]));
                if (area >= smallestArea)
                    continue;

                smallestArea = area;
                parent = candidate;
            }

            _parents[loopIndex] = parent;
        }
    }

    private Contour BuildContour(int loopIndex)
    {
        var contour = RentContour();
        contour.SetFrom(_loops[loopIndex]);
        for (var child = 0; child < _loops.Count; child++)
        {
            if (_parents[child] != loopIndex)
                continue;

            var childContour = BuildContour(child);
            Splice(contour, childContour);
            ReturnContour(childContour);
        }

        return contour;
    }

    /// <summary>
    /// Splices a nested contour into its parent at the closest pair of points, so the hole becomes a zero-width slit
    /// of the parent outline. The two bridge edges are marked to keep them free of walls.
    /// </summary>
    private void Splice(Contour parent, Contour child)
    {
        FindClosestPair(parent.Points, child.Points, out var parentIndex, out var childIndex);

        _splicePoints.Clear();
        _spliceBridgeEdges.Clear();

        for (var index = 0; index <= parentIndex; index++)
            _splicePoints.Add(parent.Points[index]);
        for (var edge = 0; edge < parentIndex; edge++)
            _spliceBridgeEdges.Add(parent.IsBridgeEdge[edge]);

        _spliceBridgeEdges.Add(true);
        for (var step = 0; step < child.Points.Count; step++)
            _splicePoints.Add(child.Points[(childIndex + step) % child.Points.Count]);
        _splicePoints.Add(child.Points[childIndex]);

        for (var step = 0; step < child.Points.Count; step++)
            _spliceBridgeEdges.Add(child.IsBridgeEdge[(childIndex + step) % child.Points.Count]);
        _spliceBridgeEdges.Add(true);

        for (var index = parentIndex; index < parent.Points.Count; index++)
            _splicePoints.Add(parent.Points[index]);
        for (var edge = parentIndex; edge < parent.Points.Count; edge++)
            _spliceBridgeEdges.Add(parent.IsBridgeEdge[edge]);

        parent.Points.Clear();
        parent.Points.AddRange(_splicePoints);
        parent.IsBridgeEdge.Clear();
        parent.IsBridgeEdge.AddRange(_spliceBridgeEdges);
    }

    private static void FindClosestPair(List<Vector3> parent, List<Vector3> child, out int parentIndex, out int childIndex)
    {
        parentIndex = 0;
        childIndex = 0;
        var closest = float.MaxValue;
        for (var i = 0; i < parent.Count; i++)
        {
            for (var j = 0; j < child.Count; j++)
            {
                var distance = Vector3.DistanceSquared(parent[i], child[j]);
                if (distance >= closest)
                    continue;

                closest = distance;
                parentIndex = i;
                childIndex = j;
            }
        }
    }

    private Contour RentContour() => _contourPool.Count > 0 ? _contourPool.Pop() : new Contour();

    private void ReturnContour(Contour contour)
    {
        contour.Clear();
        _contourPool.Push(contour);
    }

    private void AddContour(Contour contour, float depth, bool front, bool back, bool hasWalls,
                            int segments, Vector2 gainAndBias)
    {
        var count = contour.Points.Count;
        _ringIds.Clear();
        var addFrontRing = front || hasWalls;
        var addBackRing = depth > WallDepthEpsilon && (back || hasWalls);
        if (!addFrontRing && !addBackRing)
            return;

        // Bridge endpoints appear twice in a contour; both copies must reference one point so the slit stays closed
        if (addFrontRing)
        {
            _frontLookup.Clear();
            _frontIds.Clear();
            foreach (var position in contour.Points)
            {
                if (!_frontLookup.TryGetValue(position, out var point))
                {
                    point = _positions.Count;
                    _positions.Add(position);
                    _pointSamples.Add(_sampleByPosition.GetValueOrDefault(position, -1));
                    _frontLookup[position] = point;
                }

                _frontIds.Add(point);
            }
        }

        if (addBackRing)
        {
            _backLookup.Clear();
            _backIds.Clear();
            var backOffset = new Vector3(0, 0, depth);
            foreach (var position in contour.Points)
            {
                var shifted = position - backOffset;
                if (!_backLookup.TryGetValue(shifted, out var point))
                {
                    point = _positions.Count;
                    _positions.Add(shifted);
                    _pointSamples.Add(_sampleByPosition.GetValueOrDefault(position, -1));
                    _backLookup[shifted] = point;
                }

                _backIds.Add(point);
            }
        }

        // The cap follows the contour's winding, so its normal points away from the solid
        var frontNormal = SignedArea(contour.Points) > 0 ? Vector3.UnitZ : -Vector3.UnitZ;
        if (front)
            AddPolygon(_frontIds, reversed: false, frontNormal);

        if (back && addBackRing)
            AddPolygon(_backIds, reversed: true, -frontNormal);

        for (var edge = 0; edge < count; edge++)
        {
            if (!contour.IsBridgeEdge[edge])
                continue;

            var next = (edge + 1) % count;
            if (front)
                _bridgeEdgePointPairs.Add((_frontIds[edge], _frontIds[next]));
            if (back && addBackRing)
                _bridgeEdgePointPairs.Add((_backIds[edge], _backIds[next]));
        }

        if (!hasWalls)
            return;

        // Walls are built between rings; with Segments > 1 the side is split along Z, and
        // GainAndBias shifts where the split rings sit (same curve as [LinePoints]).
        _ringIds.Add(_frontIds.ToArray());
        for (var ring = 1; ring < segments; ring++)
        {
            var t = MathUtils.ApplyGainAndBias(ring / (float)segments, gainAndBias.X, gainAndBias.Y);
            var ringIds = new int[count];
            for (var i = 0; i < count; i++)
            {
                var position = contour.Points[i] - new Vector3(0, 0, depth * t);
                var point = _positions.Count;
                _positions.Add(position);
                _pointSamples.Add(_sampleByPosition.GetValueOrDefault(contour.Points[i], -1));
                ringIds[i] = point;
            }

            _ringIds.Add(ringIds);
        }

        _ringIds.Add(_backIds.ToArray());

        // The solid lies to the left of the contour direction and Z decreases towards the back ring,
        // so a -> d -> c -> b faces outwards for outlines and holes alike
        for (var edge = 0; edge < count; edge++)
        {
            if (contour.IsBridgeEdge[edge])
                continue;

            AddWallsForEdge(edge, (edge + 1) % count);
        }

        void AddWallsForEdge(int edge, int next)
        {
            for (var ring = 0; ring < segments; ring++)
            {
                var a = _ringIds[ring][edge];
                var b = _ringIds[ring][next];
                var d = _ringIds[ring + 1][edge];
                var c = _ringIds[ring + 1][next];
                var pa = _positions[a];
                var pb = _positions[b];
                var pd = _positions[d];
                var normal = Vector3.Cross(pd - pa, pb - pa);
                if (normal.LengthSquared() < 1e-14f)
                    continue;

                normal = Vector3.Normalize(normal);
                AddCorner(a, normal);
                AddCorner(d, normal);
                AddCorner(c, normal);
                AddCorner(b, normal);
                _faceOffsets.Add(_corners.Count);
                _isSide.Add(1);
            }
        }
    }

    private void AddPolygon(List<int> points, bool reversed, Vector3 normal)
    {
        for (var step = 0; step < points.Count; step++)
            AddCorner(points[reversed ? points.Count - 1 - step : step], normal);

        _faceOffsets.Add(_corners.Count);
        _isSide.Add(0);
    }

    private void AddCorner(int point, Vector3 normal)
    {
        _corners.Add(point);
        _normals.Add(normal);
    }

    private void WriteOutput(Geometry source)
    {
        var pointCount = _positions.Count;
        var primitiveCount = _faceOffsets.Count - 1;
        var vertexCount = _corners.Count;
        _output.Resize(pointCount, primitiveCount, vertexCount);
        _positions.CopyTo(_output.Positions);
        _corners.CopyTo(_output.VertexPoints);
        _faceOffsets.CopyTo(_output.PrimitiveVertexOffsets);
        _output.SetAllPrimitiveKinds(PrimitiveKinds.Polygon);
        _output.Parts = _parts.ToArray();
        _output.Attributes.Clear();
        CarryCurveAttributes(source);
        WriteUnselectedCurves(pointCount);

        if (vertexCount > 0)
        {
            var normals = _output.Attributes.GetOrCreate<Vector3>(GeometryAttributeNames.Normal, AttributeDomain.Vertex, vertexCount);
            _normals.CopyTo(normals.Values);
        }

        if (primitiveCount > 0)
        {
            var isSide = _output.Attributes.GetOrCreate<float>(GeometryAttributeNames.IsSide, AttributeDomain.Primitive, primitiveCount);
            _isSide.CopyTo(isSide.Values);
        }

        if (_parts.Count > 0)
            _partAttributes.Apply(source.Attributes, _output.Attributes, AttributeDomain.Part);

        _output.InvalidateTopologyCaches();
        if (_bridgeEdgePointPairs.Count > 0)
            WriteBridgeEdges();
    }

    private void WriteUnselectedCurves(int pointCount)
    {
        if (_keptCurves.Count == 0)
            return;

        foreach (var (primitive, isClosed) in _keptCurves)
        {
            _output.PrimitiveKind[primitive] = PrimitiveKinds.Curve;
            _output.PrimitiveClosed[primitive] = isClosed;
        }

        var handlesIn = _output.Attributes.GetOrCreate<Vector3>(GeometryAttributeNames.HandleIn, AttributeDomain.Point, pointCount).Values;
        var handlesOut = _output.Attributes.GetOrCreate<Vector3>(GeometryAttributeNames.HandleOut, AttributeDomain.Point, pointCount).Values;
        Array.Clear(handlesIn);
        Array.Clear(handlesOut);
        foreach (var (point, handleIn, handleOut) in _keptHandles)
        {
            handlesIn[point] = handleIn;
            handlesOut[point] = handleOut;
        }
    }

    private void CarryCurveAttributes(Geometry source)
    {
        _pointStencil.Clear();
        _vertexStencil.Clear();
        _primitiveStencil.Clear();
        foreach (var sample in _pointSamples)
            _samples.AddToStencil(sample, _pointStencil, source, AttributeDomain.Point);

        foreach (var point in _corners)
            _samples.AddToStencil(_pointSamples[point], _vertexStencil, source, AttributeDomain.Vertex);

        for (var face = 0; face < _faceOffsets.Count - 1; face++)
        {
            _primitiveStencil.Begin();
            var primitive = _samples.GetStrongestPrimitive(_pointSamples[_corners[_faceOffsets[face]]], source);
            if (primitive >= 0)
                _primitiveStencil.Push(primitive, 1);
        }

        _pointStencil.Apply(source.Attributes, _output.Attributes, AttributeDomain.Point, WrittenPointAttributes);
        _vertexStencil.Apply(source.Attributes, _output.Attributes, AttributeDomain.Vertex, WrittenPointAttributes);
        _primitiveStencil.Apply(source.Attributes, _output.Attributes, AttributeDomain.Primitive, WrittenPrimitiveAttributes);
    }

    /// <summary>Marks the artificial bridge edges, so downstream ops can tell them from the contour.</summary>
    private void WriteBridgeEdges()
    {
        var edges = _output.Edges.Edges;
        if (edges.Length == 0)
            return;

        var isBridge = _output.Attributes.GetOrCreate<float>(GeometryAttributeNames.IsBridge, AttributeDomain.Edge, edges.Length);
        foreach (var (a, b) in _bridgeEdgePointPairs)
        {
            var low = Math.Min(a, b);
            var high = Math.Max(a, b);
            for (var edgeIndex = 0; edgeIndex < edges.Length; edgeIndex++)
            {
                var edge = edges[edgeIndex];
                if (edge.PointA != low || edge.PointB != high)
                    continue;

                isBridge.Values[edgeIndex] = 1;
                break;
            }
        }
    }

    public IStatusProvider.StatusLevel GetStatusLevel()
    {
        return string.IsNullOrEmpty(_statusMessage) ? IStatusProvider.StatusLevel.Success : IStatusProvider.StatusLevel.Warning;
    }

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
    private readonly GeometrySelection _selection = new();

    /** Curves that aren't extruded: their primitives and point handles in the output. */
    private readonly List<(int Primitive, bool IsClosed)> _keptCurves = [];

    private readonly List<(int Point, Vector3 HandleIn, Vector3 HandleOut)> _keptHandles = [];

    private const float WallDepthEpsilon = 1e-6f;
    private const float DedupeDistanceSquared = 1e-12f;

    private readonly List<Vector3> _positions = [];
    private readonly List<int> _corners = [];
    private readonly List<int> _faceOffsets = [];
    private readonly List<Vector3> _normals = [];
    private readonly List<float> _isSide = [];
    private readonly List<PrimitivePart> _parts = [];
    private readonly List<List<Vector3>> _loops = [];
    private readonly List<List<Vector3>> _loopPool = [];
    private readonly List<Vector3> _scratch = [];
    private readonly List<int[]> _ringIds = [];
    private readonly List<int> _frontIds = [];
    private readonly List<int> _backIds = [];
    private readonly Dictionary<Vector3, int> _frontLookup = [];
    private readonly Dictionary<Vector3, int> _backLookup = [];
    private readonly Stack<Contour> _contourPool = new();
    private readonly List<Vector3> _splicePoints = [];
    private readonly List<bool> _spliceBridgeEdges = [];
    private readonly List<(int A, int B)> _bridgeEdgePointPairs = [];
    private int[] _parents = [];
    private readonly GeometryAttributeStencil _partAttributes = new();
    private readonly GeometryAttributeStencil _pointStencil = new();
    private readonly GeometryAttributeStencil _vertexStencil = new();
    private readonly GeometryAttributeStencil _primitiveStencil = new();
    private readonly GeometryCurveSamples _samples = new();
    private readonly List<int> _scratchSamples = [];

    /** Per output point: the sample of the curve point it was built from, -1 if none. */
    private readonly List<int> _pointSamples = [];

    private readonly Dictionary<Vector3, int> _sampleByPosition = [];

    /** Curve handles don't apply to polygons, and the op writes its own normals and side flags. */
    private static readonly string[] WrittenPointAttributes = [GeometryAttributeNames.HandleIn, GeometryAttributeNames.HandleOut, GeometryAttributeNames.Normal];

    private static readonly string[] WrittenPrimitiveAttributes = [GeometryAttributeNames.IsSide];
    private readonly Geometry _output = new();
    private string _statusMessage = string.Empty;

    private static Vector2 To2D(Vector3 point) => new(point.X, point.Y);

    private static float SignedArea(List<Vector3> loop)
    {
        var area = 0f;
        for (var index = 0; index < loop.Count; index++)
        {
            var a = loop[index];
            var b = loop[(index + 1) % loop.Count];
            area += a.X * b.Y - b.X * a.Y;
        }

        return area * 0.5f;
    }

    private static bool Contains(List<Vector3> loop, Vector2 point)
    {
        var inside = false;
        for (int index = 0, previous = loop.Count - 1; index < loop.Count; previous = index++)
        {
            var a = loop[index];
            var b = loop[previous];
            if ((a.Y > point.Y) != (b.Y > point.Y) && point.X < (b.X - a.X) * (point.Y - a.Y) / (b.Y - a.Y) + a.X)
                inside = !inside;
        }

        return inside;
    }

    [Input(Guid = "7c148d6e-84b6-43f5-8a09-9f88d6183b48")]
    public readonly InputSlot<Geometry> Curves = new();

    [Input(Guid = "6256a7bd-bd12-4d43-a5f2-21d0c674e225")]
    public readonly InputSlot<float> Depth = new();

    [Input(Guid = "5722145b-471e-4fa5-95c4-0308b155a096")]
    public readonly InputSlot<float> Tolerance = new();

    [Input(Guid = "2f6d8c41-9b3e-4a72-8d05-6c1e7f2a9b34")]
    public readonly InputSlot<int> Segments = new(1);

    [Input(Guid = "7a4c1e93-5d28-4b06-9f71-3e8a2c5d0b46")]
    public readonly InputSlot<Vector2> GainAndBias = new(new Vector2(0.5f, 0.5f));

    [Input(Guid = "d827b3e9-301b-4024-9ee4-7ea3f7a1a69f")]
    public readonly InputSlot<bool> Front = new();

    [Input(Guid = "5be214cd-c690-406d-b5bc-32dd1e36d56f")]
    public readonly InputSlot<bool> Back = new();

    [Input(Guid = "f3d1bfbd-349b-494a-b5a3-4ce8583c45fb")]
    public readonly InputSlot<bool> Sides = new();

    [Input(Guid = "c94a6f1e-08d7-4b53-b2e6-3d7f5a81c0e9")]
    public readonly InputSlot<string> Selection = new();
}
