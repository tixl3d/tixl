#nullable enable
using Lib.Utils;

namespace Lib.geometry.generate;

/// <summary>
/// Extrudes every polygon of a Geometry along its own face normal, keeping the walls as quads. With Region on,
/// adjacent faces whose normals differ by less than NormalThreshold are extruded as one region: the walls follow the
/// region outline and both caps copy the source faces, so a segmented cube face keeps its grid on both ends. A
/// threshold of 0 merges only faces with exactly the same normal; with Region off every face is extruded on its own.
/// Regions whose outline has holes or pinches keep their faces separate. With SourceCap off the source rings are
/// welded by position, so adjacent extrusions meet at the source outline instead of leaving duplicate boundary edges.
/// MappingCurve scales each cross-section along the extrusion; a curve from 1 to 0 turns a face or region into a
/// pyramid. Curves are ignored; use [Extrude] for curve outlines.
///
/// SourceCap keeps the source faces as a cap at their original position, EndCap adds the cap at the end of the
/// extrusion and Sides the walls, so the default produces a closed extrusion per region. Point and vertex attributes
/// are carried onto the caps and walls, each face takes the primitive attributes of the polygon it was built from,
/// and part attributes follow the parts.
/// </summary>
[Guid("64b69f74-aeb3-4775-8fa7-8e676f50a898")]
internal sealed class ExtrudeFaces : Instance<ExtrudeFaces>, IStatusProvider
{
    [Output(Guid = "5519e1de-c1d5-41c3-ad6f-e32e0c7f689d")]
    public readonly Slot<Geometry?> Result = new();

    public ExtrudeFaces()
    {
        Result.UpdateAction = Update;
    }

    private void Update(EvaluationContext context)
    {
        var source = Geometry.GetValue(context);
        var depth = MathF.Max(Depth.GetValue(context), 0);
        var segments = Math.Clamp(Segments.GetValue(context), 1, 64);
        var gainAndBias = GainAndBias.GetValue(context);
        var sourceCap = SourceCap.GetValue(context);
        var endCap = EndCap.GetValue(context);
        var sides = Sides.GetValue(context);
        var region = Region.GetValue(context);
        var normalThreshold = Math.Clamp(NormalThreshold.GetValue(context), 0f, 180f);
        var mappingCurve = MappingCurve.GetValue(context);
        _statusMessage = string.Empty;

        if (source == null || source.PrimitiveCount == 0)
        {
            Result.Value = null;
            return;
        }

        Build(source, depth, sourceCap, endCap, sides, segments, gainAndBias, region, normalThreshold, mappingCurve);
        if (_builder.PrimitiveCount == 0)
        {
            _statusMessage = "No polygons to extrude.";
            Result.Value = null;
            return;
        }

        Result.Value = _builder.Output;
    }

    private void Build(Geometry source, float depth, bool sourceCap, bool endCap, bool sides, int segments,
                       Vector2 gainAndBias, bool region, float normalThreshold, Curve? mappingCurve)
    {
        _builder.Begin(!sourceCap);
        var positions = source.Positions;
        var offsets = source.PrimitiveVertexOffsets;
        var vertexPoints = source.VertexPoints;
        var edges = source.Edges;
        var primitiveCount = source.PrimitiveCount;
        EnsureLength(ref _faceNormals, primitiveCount);
        if (region)
        {
            EnsureLength(ref _visited, primitiveCount);
            EnsureLength(ref _regionIds, primitiveCount);
            Array.Clear(_visited, 0, primitiveCount);
            Array.Fill(_regionIds, -1, 0, primitiveCount);
        }

        _nextRegionId = 0;

        for (var primitive = 0; primitive < primitiveCount; primitive++)
        {
            if (source.PrimitiveKind[primitive] != PrimitiveKinds.Polygon)
            {
                _faceNormals[primitive] = Vector3.Zero;
                continue;
            }

            var normal = PolygonTriangulator.GetFaceNormal(positions, vertexPoints, offsets[primitive], offsets[primitive + 1]);
            _faceNormals[primitive] = normal.LengthSquared() > 1e-20f ? Vector3.Normalize(normal) : Vector3.Zero;
        }

        var minCos = normalThreshold <= 0f ? 1f - 1e-6f : MathF.Cos(normalThreshold * MathF.PI / 180f);
        var hasParts = source.Parts.Length > 0;
        var partCount = hasParts ? source.Parts.Length : 1;
        for (var partIndex = 0; partIndex < partCount; partIndex++)
        {
            var primitiveStart = hasParts ? source.Parts[partIndex].PrimitiveStart : 0;
            var primitiveEnd = hasParts ? primitiveStart + source.Parts[partIndex].PrimitiveCount : primitiveCount;
            var partStart = _builder.PrimitiveCount;
            for (var primitive = primitiveStart; primitive < primitiveEnd; primitive++)
            {
                if (source.PrimitiveKind[primitive] != PrimitiveKinds.Polygon || _faceNormals[primitive] == Vector3.Zero)
                    continue;

                if (!region)
                {
                    AddFace(source, primitive, depth, sourceCap, endCap, sides, segments, gainAndBias, mappingCurve);
                    continue;
                }

                if (_visited[primitive])
                    continue;

                CollectRegion(source, edges, primitiveStart, primitiveEnd, primitive, minCos);
                if (_regionFaces.Count > 1 && TryAddRegion(source, edges, depth, sourceCap, endCap, sides, segments, gainAndBias, mappingCurve))
                    continue;

                foreach (var face in _regionFaces)
                    AddFace(source, face, depth, sourceCap, endCap, sides, segments, gainAndBias, mappingCurve);
            }

            if (_builder.PrimitiveCount == partStart)
                continue;

            var pivot = hasParts ? source.Parts[partIndex].Pivot : Vector3.Zero;
            var id = hasParts ? source.Parts[partIndex].Id : 0;
            var seed = hasParts ? source.Parts[partIndex].SeedIndex : 0;
            _builder.AddPart(partStart, _builder.PrimitiveCount - partStart, pivot, id, seed, partIndex);
        }

        _builder.Finish(source);
    }

    /// <summary>Grows a connected region of faces with adjacent normals within the threshold into the reusable list.</summary>
    private void CollectRegion(Geometry source, EdgeTopology edges, int partStart, int partEnd, int seed, float minCos)
    {
        var regionId = _nextRegionId++;
        _regionFaces.Clear();
        _regionFaces.Add(seed);
        _visited[seed] = true;
        _regionIds[seed] = regionId;

        for (var index = 0; index < _regionFaces.Count; index++)
        {
            var face = _regionFaces[index];
            var start = source.PrimitiveVertexOffsets[face];
            var end = source.PrimitiveVertexOffsets[face + 1];
            for (var corner = start; corner < end; corner++)
            {
                var edge = edges.Edges[edges.CornerEdgeIndices[corner]];
                var other = edge.Face0 == face ? edge.Face1 : edge.Face0;
                if (other < partStart || other >= partEnd || _visited[other])
                    continue;

                if (source.PrimitiveKind[other] != PrimitiveKinds.Polygon
                    || _faceNormals[other] == Vector3.Zero
                    || Vector3.Dot(_faceNormals[face], _faceNormals[other]) < minCos)
                    continue;

                _visited[other] = true;
                _regionIds[other] = regionId;
                _regionFaces.Add(other);
            }
        }

        _currentRegionId = regionId;
    }

    /// <summary>
    /// Extrudes the whole region along its average normal. The region outline must be one closed loop; regions with
    /// holes or pinched corners return false and are extruded face by face.
    /// </summary>
    private bool TryAddRegion(Geometry source, EdgeTopology edges, float depth, bool sourceCap, bool endCap, bool sides,
                              int segments, Vector2 gainAndBias, Curve? mappingCurve)
    {
        var normal = Vector3.Zero;
        foreach (var face in _regionFaces)
            normal += _faceNormals[face];
        if (normal.LengthSquared() < 1e-20f)
            return false;

        normal = Vector3.Normalize(normal);
        _nextPoint.Clear();
        _pointVertex.Clear();
        _loop.Clear();
        var firstPoint = -1;
        foreach (var face in _regionFaces)
        {
            var start = source.PrimitiveVertexOffsets[face];
            var end = source.PrimitiveVertexOffsets[face + 1];
            for (var corner = start; corner < end; corner++)
            {
                var edge = edges.Edges[edges.CornerEdgeIndices[corner]];
                var other = edge.Face0 == face ? edge.Face1 : edge.Face0;
                if (other >= 0 && _regionIds[other] == _currentRegionId)
                    continue;

                var from = source.VertexPoints[corner];
                var to = source.VertexPoints[corner + 1 == end ? start : corner + 1];
                if (!_nextPoint.TryAdd(from, to))
                    return false;

                _pointVertex[from] = corner;
                if (firstPoint < 0)
                    firstPoint = from;
            }
        }

        if (firstPoint < 0)
            return false;

        var current = firstPoint;
        do
        {
            _loop.Add(current);
            if (!_nextPoint.TryGetValue(current, out current) || _loop.Count > _nextPoint.Count)
                return false;
        }
        while (current != firstPoint);

        if (_loop.Count != _nextPoint.Count || _loop.Count < 3)
            return false;

        var contour = _builder.RentContour();
        foreach (var point in _loop)
        {
            contour.Points.Add(source.Positions[point]);
            var vertex = _pointVertex[point];
            contour.Samples.Add(_builder.AddSample(vertex, vertex, 0));
            contour.IsBridgeEdge.Add(false);
        }

        _builder.AddContour(contour, normal, depth, sourceCap, endCap, sides, segments, gainAndBias, source, _regionFaces, mappingCurve);
        _builder.ReturnContour(contour);
        return true;
    }

    private void AddFace(Geometry source, int primitive, float depth, bool sourceCap, bool endCap, bool sides, int segments,
                         Vector2 gainAndBias, Curve? mappingCurve)
    {
        var primitiveStart = source.PrimitiveVertexOffsets[primitive];
        var primitiveEnd = source.PrimitiveVertexOffsets[primitive + 1];
        var contour = _builder.RentContour();
        for (var corner = primitiveStart; corner < primitiveEnd; corner++)
        {
            contour.Points.Add(source.Positions[source.VertexPoints[corner]]);
            contour.Samples.Add(_builder.AddSample(corner, corner, 0));
            contour.IsBridgeEdge.Add(false);
        }

        _builder.AddContour(contour, _faceNormals[primitive], depth, sourceCap, endCap, sides, segments, gainAndBias, scaleCurve: mappingCurve);
        _builder.ReturnContour(contour);
    }

    private static void EnsureLength<T>(ref T[] array, int length)
    {
        if (array.Length < length)
            array = new T[length];
    }

    public IStatusProvider.StatusLevel GetStatusLevel()
    {
        return string.IsNullOrEmpty(_statusMessage) ? IStatusProvider.StatusLevel.Success : IStatusProvider.StatusLevel.Warning;
    }

    public string GetStatusMessage() => _statusMessage;

    private readonly GeometryExtrusionBuilder _builder = new();
    private readonly List<int> _regionFaces = [];
    private readonly List<int> _loop = [];
    private readonly Dictionary<int, int> _nextPoint = [];
    private readonly Dictionary<int, int> _pointVertex = [];
    private Vector3[] _faceNormals = [];
    private bool[] _visited = [];
    private int[] _regionIds = [];
    private int _nextRegionId;
    private int _currentRegionId;
    private string _statusMessage = string.Empty;

        [Input(Guid = "2d7529ce-dca5-4bc4-a4df-682482ea1ff2")]
        public readonly InputSlot<T3.Core.DataTypes.Geometry> Geometry = new InputSlot<T3.Core.DataTypes.Geometry>();

        [Input(Guid = "032ecbda-2acb-4c8a-8a9d-dd569b87779c")]
        public readonly InputSlot<float> Depth = new InputSlot<float>();

        [Input(Guid = "21db3864-f5b2-4b68-94c9-2a585a32d54e")]
        public readonly InputSlot<int> Segments = new InputSlot<int>();

        [Input(Guid = "88bb2788-b55e-4a22-a3f6-eb83c2eaa1dc")]
        public readonly InputSlot<System.Numerics.Vector2> GainAndBias = new InputSlot<System.Numerics.Vector2>();

        [Input(Guid = "cc5beeab-8eeb-43e7-b76a-dc27d496559e")]
        public readonly InputSlot<T3.Core.DataTypes.Curve> MappingCurve = new InputSlot<T3.Core.DataTypes.Curve>();

        [Input(Guid = "cb2d2b98-f070-4817-af43-1b8174267153")]
        public readonly InputSlot<bool> SourceCap = new InputSlot<bool>();

        [Input(Guid = "4a86f5d9-a6cd-4343-8e07-051aaa53d15f")]
        public readonly InputSlot<bool> EndCap = new InputSlot<bool>();

        [Input(Guid = "7fde32fa-85c5-4afe-94b8-b544e1571546")]
        public readonly InputSlot<bool> Sides = new InputSlot<bool>();

        [Input(Guid = "aba1949d-c4ad-47b7-8624-48f7a4f5be0d")]
        public readonly InputSlot<bool> Region = new InputSlot<bool>();

        [Input(Guid = "0cac2990-cb3e-4f52-9877-a9fc99d6ecb5")]
        public readonly InputSlot<float> NormalThreshold = new InputSlot<float>();
}
