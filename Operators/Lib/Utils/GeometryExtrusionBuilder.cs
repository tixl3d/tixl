#nullable enable
using System;
using System.Collections.Generic;
using T3.Core.DataTypes;
using T3.Core.Utils;

namespace Lib.Utils;

/// <summary>
/// Builds a simple solid from closed contours: source and end caps stay N-gons, walls stay quads, and point,
/// vertex, primitive and part attributes are carried from the source samples. A contour is either a closed curve
/// outline or a polygon face, so [Extrude] and [ExtrudeFaces] share this builder.
/// </summary>
internal sealed class GeometryExtrusionBuilder
{
    /// <summary>A closed outline with the source sample of each point; bridge edges get no walls.</summary>
    public sealed class Contour
    {
        public readonly List<Vector3> Points = [];
        public readonly List<int> Samples = [];
        public readonly List<bool> IsBridgeEdge = [];

        public void Clear()
        {
            Points.Clear();
            Samples.Clear();
            IsBridgeEdge.Clear();
        }
    }

    public Geometry Output => _output;
    public int PrimitiveCount => _faceOffsets.Count - 1;

    /// <param name="weldSourcePoints">
    /// Shares source-ring points between contours with the same position. Used when no source cap closes each
    /// contour, so adjacent extrusions meet at the source outline instead of leaving duplicated boundary edges.
    /// </param>
    public void Begin(bool weldSourcePoints = false)
    {
        _weldSourcePoints = weldSourcePoints;
        _weldSourceLookup.Clear();
        _positions.Clear();
        _corners.Clear();
        _faceOffsets.Clear();
        _faceOffsets.Add(0);
        _normals.Clear();
        _isSide.Clear();
        _parts.Clear();
        _partAttributes.Clear();
        _bridgeEdgePointPairs.Clear();
        _samples.Clear();
        _pointSamples.Clear();
        _ringIds.Clear();
        _sourceIds.Clear();
        _endIds.Clear();
        _sourceLookup.Clear();
        _endLookup.Clear();
    }

    public void AddPart(int primitiveStart, int primitiveCount, Vector3 pivot, int id, int seedIndex, int sourcePartIndex)
    {
        _parts.Add(new PrimitivePart(primitiveStart, primitiveCount, pivot, id, seedIndex));
        _partAttributes.AddCopy(sourcePartIndex);
    }

    public int AddSample(int vertexA, int vertexB, float t) => _samples.Add(vertexA, vertexB, t);

    public void FlattenCurve(CurveView curve, float tolerance, List<Vector3> target, List<int> samples)
    {
        _samples.Flatten(curve, tolerance, target, samples);
    }

    public Contour RentContour() => _contourPool.Count > 0 ? _contourPool.Pop() : new Contour();

    public void ReturnContour(Contour contour)
    {
        contour.Clear();
        _contourPool.Push(contour);
    }

    /// <summary>Two perpendicular vectors whose cross product is <paramref name="direction"/>.</summary>
    public static void GetPlaneBasis(Vector3 direction, out Vector3 u, out Vector3 v)
    {
        var helper = MathF.Abs(direction.Z) < 0.9f ? Vector3.UnitZ : Vector3.UnitY;
        u = Vector3.Normalize(Vector3.Cross(helper, direction));
        v = Vector3.Cross(direction, u);
    }

    public static float SignedArea(List<Vector3> loop, Vector3 u, Vector3 v)
    {
        var area = 0f;
        for (var index = 0; index < loop.Count; index++)
        {
            var a = loop[index];
            var b = loop[(index + 1) % loop.Count];
            area += Vector3.Dot(a, u) * Vector3.Dot(b, v) - Vector3.Dot(b, u) * Vector3.Dot(a, v);
        }

        return area * 0.5f;
    }

    public void AddContour(Contour contour, Vector3 direction, float depth, bool sourceCap, bool endCap, bool sides,
                           int segments, Vector2 gainAndBias, Geometry? capSource = null, List<int>? capFaces = null)
    {
        var count = contour.Points.Count;
        if (count < 3)
            return;

        var hasBridgeEdges = contour.IsBridgeEdge.Count == count;
        var hasSamples = contour.Samples.Count == count;
        _ringIds.Clear();
        var isFlat = depth <= WallDepthEpsilon;
        var hasWalls = sides && !isFlat;
        var addSourceRing = sourceCap || hasWalls;
        var addEndRing = !isFlat && (endCap || hasWalls);
        if (!addSourceRing && !addEndRing)
            return;

        // Bridge endpoints appear twice in a contour; both copies must reference one point so the slit stays closed
        if (addSourceRing)
        {
            var lookup = _weldSourcePoints ? _weldSourceLookup : _sourceLookup;
            if (!_weldSourcePoints)
                _sourceLookup.Clear();

            _sourceIds.Clear();
            for (var i = 0; i < count; i++)
            {
                var position = contour.Points[i];
                if (!lookup.TryGetValue(position, out var point))
                {
                    point = _positions.Count;
                    _positions.Add(position);
                    _pointSamples.Add(hasSamples ? contour.Samples[i] : -1);
                    lookup[position] = point;
                }

                _sourceIds.Add(point);
            }
        }

        if (addEndRing)
        {
            _endLookup.Clear();
            _endIds.Clear();
            var endOffset = direction * depth;
            for (var i = 0; i < count; i++)
            {
                var shifted = contour.Points[i] + endOffset;
                if (!_endLookup.TryGetValue(shifted, out var point))
                {
                    point = _positions.Count;
                    _positions.Add(shifted);
                    _pointSamples.Add(hasSamples ? contour.Samples[i] : -1);
                    _endLookup[shifted] = point;
                }

                _endIds.Add(point);
            }
        }

        GetPlaneBasis(direction, out var u, out var v);
        var isCounterClockwise = SignedArea(contour.Points, u, v) > 0;

        // A flat cap keeps the contour's winding; the caps of a solid face away from each other
        if (sourceCap)
        {
            if (capSource != null && capFaces != null)
                AddTopologyCap(capSource, capFaces, _sourceLookup, Vector3.Zero, reverse: !isFlat);
            else if (isFlat)
                AddPolygon(_sourceIds, reversed: false, isCounterClockwise ? direction : -direction);
            else
                AddPolygon(_sourceIds, reversed: isCounterClockwise, -direction);
        }

        if (endCap && addEndRing)
        {
            if (capSource != null && capFaces != null)
                AddTopologyCap(capSource, capFaces, _endLookup, direction * depth, reverse: false);
            else
                AddPolygon(_endIds, reversed: !isCounterClockwise, direction);
        }

        for (var edge = 0; edge < count; edge++)
        {
            if (!hasBridgeEdges || !contour.IsBridgeEdge[edge])
                continue;

            var next = (edge + 1) % count;
            if (sourceCap)
                _bridgeEdgePointPairs.Add((_sourceIds[edge], _sourceIds[next]));
            if (endCap && addEndRing)
                _bridgeEdgePointPairs.Add((_endIds[edge], _endIds[next]));
        }

        if (!hasWalls)
            return;

        // Walls are built between rings; with Segments > 1 the side is split along the direction, and
        // GainAndBias shifts where the split rings sit (same curve as [LinePoints]).
        _ringIds.Add(_sourceIds.ToArray());
        for (var ring = 1; ring < segments; ring++)
        {
            var t = MathUtils.ApplyGainAndBias(ring / (float)segments, gainAndBias.X, gainAndBias.Y);
            var ringIds = new int[count];
            for (var i = 0; i < count; i++)
            {
                var position = contour.Points[i] + direction * (depth * t);
                var point = _positions.Count;
                _positions.Add(position);
                _pointSamples.Add(hasSamples ? contour.Samples[i] : -1);
                ringIds[i] = point;
            }

            _ringIds.Add(ringIds);
        }

        _ringIds.Add(_endIds.ToArray());

        // The solid lies to the left of the contour direction and the end ring sits towards the direction,
        // so a -> b -> c -> d faces outwards for outlines and holes alike
        for (var edge = 0; edge < count; edge++)
        {
            if (hasBridgeEdges && contour.IsBridgeEdge[edge])
                continue;

            AddWallsForEdge(edge, (edge + 1) % count);
        }
    }

    public void Finish(Geometry source)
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
        CarryAttributes(source);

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

    /// <summary>
    /// Adds a cap as copies of the source faces instead of one N-gon. Boundary points come from the matching wall
    /// ring so walls and cap stay connected; interior points are shared between the copied faces.
    /// </summary>
    private void AddTopologyCap(Geometry source, List<int> faces, Dictionary<Vector3, int> lookup, Vector3 offset,
                                bool reverse)
    {
        var positions = source.Positions;
        var vertexPoints = source.VertexPoints;
        var offsets = source.PrimitiveVertexOffsets;
        foreach (var face in faces)
        {
            var start = offsets[face];
            var end = offsets[face + 1];
            var normal = PolygonTriangulator.GetFaceNormal(positions, vertexPoints, start, end);
            if (normal.LengthSquared() < 1e-20f)
                continue;

            normal = Vector3.Normalize(normal);
            if (reverse)
                normal = -normal;

            var cornerCount = end - start;
            for (var step = 0; step < cornerCount; step++)
            {
                var corner = reverse ? end - 1 - step : start + step;
                var point = vertexPoints[corner];
                var shifted = positions[point] + offset;
                if (!lookup.TryGetValue(shifted, out var outputPoint))
                {
                    outputPoint = _positions.Count;
                    _positions.Add(shifted);
                    _pointSamples.Add(_samples.Add(corner, corner, 0));
                    lookup[shifted] = outputPoint;
                }

                AddCorner(outputPoint, normal);
            }

            _faceOffsets.Add(_corners.Count);
            _isSide.Add(0);
        }
    }

    private void AddWallsForEdge(int edge, int next)
    {
        for (var ring = 0; ring < _ringIds.Count - 1; ring++)
        {
            var a = _ringIds[ring][edge];
            var b = _ringIds[ring][next];
            var c = _ringIds[ring + 1][next];
            var d = _ringIds[ring + 1][edge];
            var pa = _positions[a];
            var pb = _positions[b];
            var pd = _positions[d];
            var normal = Vector3.Cross(pb - pa, pd - pa);
            if (normal.LengthSquared() < 1e-14f)
                continue;

            normal = Vector3.Normalize(normal);
            AddCorner(a, normal);
            AddCorner(b, normal);
            AddCorner(c, normal);
            AddCorner(d, normal);
            _faceOffsets.Add(_corners.Count);
            _isSide.Add(1);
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

    private void CarryAttributes(Geometry source)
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

    private const float WallDepthEpsilon = 1e-6f;

    private readonly List<Vector3> _positions = [];
    private readonly List<int> _corners = [];
    private readonly List<int> _faceOffsets = [];
    private readonly List<Vector3> _normals = [];
    private readonly List<float> _isSide = [];
    private readonly List<PrimitivePart> _parts = [];
    private readonly List<int[]> _ringIds = [];
    private readonly List<int> _sourceIds = [];
    private readonly List<int> _endIds = [];
    private readonly Dictionary<Vector3, int> _sourceLookup = [];
    private readonly Dictionary<Vector3, int> _weldSourceLookup = [];
    private readonly Dictionary<Vector3, int> _endLookup = [];
    private bool _weldSourcePoints;
    private readonly Stack<Contour> _contourPool = new();
    private readonly List<(int A, int B)> _bridgeEdgePointPairs = [];
    private readonly GeometryAttributeStencil _partAttributes = new();
    private readonly GeometryAttributeStencil _pointStencil = new();
    private readonly GeometryAttributeStencil _vertexStencil = new();
    private readonly GeometryAttributeStencil _primitiveStencil = new();
    private readonly GeometryCurveSamples _samples = new();

    /** Per output point: the sample of the source element it was built from, -1 if none. */
    private readonly List<int> _pointSamples = [];

    /** Curve handles don't apply to polygons, and the builder writes its own normals and side flags. */
    private static readonly string[] WrittenPointAttributes = [GeometryAttributeNames.HandleIn, GeometryAttributeNames.HandleOut, GeometryAttributeNames.Normal];

    private static readonly string[] WrittenPrimitiveAttributes = [GeometryAttributeNames.IsSide];
    private readonly Geometry _output = new();
}
