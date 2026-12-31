#nullable enable
using System;
using System.Collections.Generic;
using System.Numerics;
using LibTessDotNet;
using T3.Core.DataTypes;

namespace Lib.Utils;

/// <summary>
/// The cross-section that <see cref="ProfileSweeper"/> moves through space: per part of a geometry the filled area of its
/// closed curves, read in their XY plane, and the edges around it. Open curves become edges without an area. Points and
/// attributes are kept until the source changes, so an animated sweep doesn't fill its profile again.
/// </summary>
internal sealed class SweptProfile
{
    /// <param name="FlatShading">Every edge gets its own normal. Otherwise corners flatter than SmoothAngleDeg are smooth.</param>
    public readonly record struct Settings(float Tolerance, bool EvenOdd, bool UsePolygonCaps, bool FlatShading, float SmoothAngleDeg);

    /// <summary>The faces and edges of one source part. Open chains come after the outlines of the area.</summary>
    public readonly record struct Section(int SourcePart, int FaceStart, int FaceCount, int EdgeStart, int EdgeCount, int OpenChainStart, int OpenChainCount,
                                          int PointStart, int PointCount, Vector2 Min, Vector2 Max);

    /// <summary>
    /// A straight piece of an outline. The area lies on its left, and the normals point away from it. Points, vertices
    /// and primitive refer to <see cref="Geometry"/>.
    /// </summary>
    public readonly record struct Edge(int PointA, int PointB, int VertexA, int VertexB, int Primitive, Vector2 NormalA, Vector2 NormalB, float UA, float UB);

    /// <summary>The filled and flattened profile, with its attributes.</summary>
    public Geometry Geometry { get; private set; } = new();

    public List<Section> Sections { get; } = [];
    public List<Edge> Edges { get; } = [];

    /// <summary>Primitives of <see cref="Geometry"/> that fill the area, counter-clockwise.</summary>
    public List<int> Faces { get; } = [];

    /// <summary>The points used by the edges, section by section.</summary>
    public List<int> OutlinePoints { get; } = [];

    /// <summary>Ranges of <see cref="Edges"/> that form one open curve.</summary>
    public List<(int Start, int Count)> OpenChains { get; } = [];

    /// <summary>The filled area with its slits, whose first points are those of <see cref="Geometry"/>. Has edge attributes.</summary>
    public Geometry FilledArea { get; private set; } = new();

    /// <summary>Flattens and fills the curves of the source. Follow with <see cref="Collect"/>.</summary>
    public void Load(Geometry source, in Settings settings)
    {
        if (ReferenceEquals(source, _source) && source.Version == _sourceVersion && settings == _settings)
            return;

        _source = source;
        _sourceVersion = source.Version;
        _settings = settings;
        _isCollected = false;

        _builder.UsePolygonCaps = settings.UsePolygonCaps;
        _builder.CarryVertexAttributes = true;
        _builder.Begin();
        _samples.Clear();
        _openPositions.Clear();
        _openSamples.Clear();
        _openPrimitives.Clear();
        _openParts.Clear();
        var curves = source.Curves;
        var partCount = Math.Max(source.Parts.Length, 1);
        for (var partIndex = 0; partIndex < partCount; partIndex++)
        {
            var part = source.Parts.Length > 0 ? source.Parts[partIndex] : new PrimitivePart(0, source.PrimitiveCount, Vector3.Zero, 0, 0);
            var end = part.PrimitiveStart + part.PrimitiveCount;

            // Walls of any depth know the attributes and smooth normals of each outline edge
            _builder.BuildPart(source, curves, part.PrimitiveStart, end, settings.Tolerance, depth: 1, bevel: 0, bevelSegments: 1, weight: 0,
                               settings.FlatShading, settings.SmoothAngleDeg, front: true, back: false, sides: true,
                               settings.EvenOdd ? WindingRule.EvenOdd : WindingRule.NonZero, partIndex, Vector3.Zero, partIndex, partIndex);

            var openStart = _openPrimitives.Count;
            for (var primitive = part.PrimitiveStart; primitive < end; primitive++)
            {
                if (source.PrimitiveKind[primitive] == PrimitiveKinds.Curve && !source.PrimitiveClosed[primitive])
                    AddOpenCurve(curves[primitive], settings.Tolerance);
            }

            if (_openPrimitives.Count > openStart)
                _openParts.Add(new PrimitivePart(openStart, _openPrimitives.Count - openStart, Vector3.Zero, partIndex, partIndex));
        }

        _builder.Finish(_filled, source, sideAttribute: string.Empty, insetAttribute: string.Empty);
        WriteOpenCurves(source);
    }

    /// <summary>Whether a source part reaches to both sides of a line in the XY plane, and which side it reaches further to.</summary>
    /// <param name="side">1 or -1.</param>
    public bool CrossesLine(Vector2 center, Vector2 normal, float tolerance, out int side)
    {
        var partCount = Math.Max(_source?.Parts.Length ?? 0, 1);
        if (_partExtents.Length < partCount)
            _partExtents = new Vector2[partCount];

        Array.Clear(_partExtents, 0, partCount);
        AddExtents(_filled, center, normal);
        AddExtents(_open, center, normal);

        var isCrossing = false;
        var total = Vector2.Zero;
        for (var partIndex = 0; partIndex < partCount; partIndex++)
        {
            var extent = _partExtents[partIndex];
            isCrossing |= extent.X < -tolerance && extent.Y > tolerance;
            total = new Vector2(MathF.Min(total.X, extent.X), MathF.Max(total.Y, extent.Y));
        }

        side = -total.X > total.Y + tolerance ? -1 : 1;
        return isCrossing;
    }

    /// <summary>The largest distance of a point from a center, to derive tolerances from.</summary>
    public float GetExtent(Vector2 center)
    {
        var largest = 0f;
        foreach (var position in _filled.Positions)
            largest = MathF.Max(largest, Vector2.DistanceSquared(ToSection(position), center));

        foreach (var position in _open.Positions)
            largest = MathF.Max(largest, Vector2.DistanceSquared(ToSection(position), center));

        return MathF.Sqrt(largest);
    }

    /// <summary>Collects the sections, faces and edges of the complete profile.</summary>
    public void Collect() => Collect(false, default, default);

    /// <summary>Like <see cref="Collect()"/>, but only of what lies on the side of a line that its normal points to.</summary>
    public void CollectClipped(Vector2 center, Vector2 normal) => Collect(true, center, normal);

    /// <summary>Reverses an open chain, so its other side counts as the outside.</summary>
    public void FlipOpenChain(int chain)
    {
        var (start, count) = OpenChains[chain];
        Edges.Reverse(start, count);
        for (var index = start; index < start + count; index++)
        {
            var edge = Edges[index];
            Edges[index] = new Edge(edge.PointB, edge.PointA, edge.VertexB, edge.VertexA, edge.Primitive, -edge.NormalB, -edge.NormalA, 1 - edge.UB, 1 - edge.UA);
        }
    }

    private void AddOpenCurve(CurveView curve, float tolerance)
    {
        _flattened.Clear();
        _flattenedSamples.Clear();
        _samples.Flatten(curve, tolerance, _flattened, _flattenedSamples);
        var start = _openPositions.Count;
        for (var index = 0; index < _flattened.Count; index++)
        {
            var position = new Vector3(_flattened[index].X, _flattened[index].Y, 0);
            if (_openPositions.Count > start && Vector3.DistanceSquared(_openPositions[^1], position) <= MinDistanceSquared)
                continue;

            _openPositions.Add(position);
            _openSamples.Add(_flattenedSamples[index]);
        }

        if (_openPositions.Count - start >= 2)
        {
            _openPrimitives.Add((start, curve.PrimitiveIndex));
            return;
        }

        _openPositions.RemoveRange(start, _openPositions.Count - start);
        _openSamples.RemoveRange(start, _openSamples.Count - start);
    }

    private void WriteOpenCurves(Geometry source)
    {
        var pointCount = _openPositions.Count;
        _open.Resize(pointCount, _openPrimitives.Count, pointCount);
        _open.SetAllPrimitiveKinds(PrimitiveKinds.Curve);
        _openPositions.CopyTo(_open.Positions);
        _pointStencil.Clear();
        _vertexStencil.Clear();
        for (var point = 0; point < pointCount; point++)
        {
            _open.VertexPoints[point] = point;
            _samples.AddToStencil(_openSamples[point], _pointStencil, source, AttributeDomain.Point);
            _samples.AddToStencil(_openSamples[point], _vertexStencil, source, AttributeDomain.Vertex);
        }

        _primitiveStencil.Clear();
        for (var primitive = 0; primitive < _openPrimitives.Count; primitive++)
        {
            _open.PrimitiveVertexOffsets[primitive] = _openPrimitives[primitive].Start;
            _primitiveStencil.AddCopy(_openPrimitives[primitive].Source);
        }

        _open.PrimitiveVertexOffsets[_openPrimitives.Count] = pointCount;
        if (_open.Parts.Length != _openParts.Count)
            _open.Parts = new PrimitivePart[_openParts.Count];

        _openParts.CopyTo(_open.Parts);
        _open.Attributes.Clear();
        if (pointCount > 0)
        {
            _pointStencil.Apply(source.Attributes, _open.Attributes, AttributeDomain.Point, _handleAttributes);
            _vertexStencil.Apply(source.Attributes, _open.Attributes, AttributeDomain.Vertex);
            _primitiveStencil.Apply(source.Attributes, _open.Attributes, AttributeDomain.Primitive);
        }

        _open.InvalidateTopologyCaches();
    }

    /** Smallest and largest distance from the line per source part. */
    private void AddExtents(Geometry geometry, Vector2 center, Vector2 normal)
    {
        foreach (var part in geometry.Parts)
        {
            var extent = _partExtents[part.Id];
            var vertexEnd = geometry.PrimitiveVertexOffsets[part.PrimitiveStart + part.PrimitiveCount];
            for (var vertex = geometry.PrimitiveVertexOffsets[part.PrimitiveStart]; vertex < vertexEnd; vertex++)
            {
                var distance = Vector2.Dot(ToSection(geometry.Positions[geometry.VertexPoints[vertex]]) - center, normal);
                extent = new Vector2(MathF.Min(extent.X, distance), MathF.Max(extent.Y, distance));
            }

            _partExtents[part.Id] = extent;
        }
    }

    private void Collect(bool isClipped, Vector2 center, Vector2 normal)
    {
        var clip = (isClipped, center, normal);
        if (_isCollected && clip == _clip)
            return;

        _clip = clip;
        _isCollected = true;
        var filled = _filled;
        var open = _open;
        if (isClipped)
        {
            var center3 = new Vector3(center, 0);
            var normal3 = new Vector3(normal, 0);
            filled = _filledCut.Apply(_filled, center3, normal3, GeometryPlaneCut.GetTolerance(_filled, center3));
            open = _openCut.Apply(_open, center3, normal3, GeometryPlaneCut.GetTolerance(_open, center3));
        }

        FilledArea = filled;
        _combined.Clear();
        if (filled.PrimitiveCount > 0)
            _combined.Add(filled);

        if (open.PrimitiveCount > 0)
            _combined.Add(open);

        Geometry = _combined.Count > 0 ? _combiner.Combine(_combined) : filled;

        Sections.Clear();
        Edges.Clear();
        Faces.Clear();
        OutlinePoints.Clear();
        OpenChains.Clear();
        if (_pointSections.Length < Geometry.PointCount)
            _pointSections = new int[Geometry.PointCount];

        Array.Clear(_pointSections, 0, Geometry.PointCount);

        // Both lists are ordered by source part
        int filledPart = 0, openPart = 0;
        while (filledPart < filled.Parts.Length || openPart < open.Parts.Length)
        {
            var filledSource = filledPart < filled.Parts.Length ? filled.Parts[filledPart].Id : int.MaxValue;
            var openSource = openPart < open.Parts.Length ? open.Parts[openPart].Id : int.MaxValue;
            var sourcePart = Math.Min(filledSource, openSource);
            var faceStart = Faces.Count;
            var edgeStart = Edges.Count;
            var chainStart = OpenChains.Count;
            if (filledSource == sourcePart)
                CollectOutlines(filled.Parts[filledPart++], edgeStart);

            if (openSource == sourcePart)
                CollectOpenChains(open.Parts[openPart++], filled.PrimitiveCount);

            if (Edges.Count > edgeStart)
                AddSection(sourcePart, faceStart, edgeStart, chainStart);
        }
    }

    private void AddSection(int sourcePart, int faceStart, int edgeStart, int chainStart)
    {
        var pointStart = OutlinePoints.Count;
        var sectionId = Sections.Count + 1;
        var min = new Vector2(float.MaxValue);
        var max = new Vector2(float.MinValue);
        for (var index = edgeStart; index < Edges.Count; index++)
        {
            AddOutlinePoint(Edges[index].PointA, sectionId, ref min, ref max);
            AddOutlinePoint(Edges[index].PointB, sectionId, ref min, ref max);
        }

        Sections.Add(new Section(sourcePart, faceStart, Faces.Count - faceStart, edgeStart, Edges.Count - edgeStart,
                                 chainStart, OpenChains.Count - chainStart, pointStart, OutlinePoints.Count - pointStart, min, max));
    }

    private void AddOutlinePoint(int point, int sectionId, ref Vector2 min, ref Vector2 max)
    {
        if (_pointSections[point] == sectionId)
            return;

        _pointSections[point] = sectionId;
        OutlinePoints.Add(point);
        var position = ToSection(Geometry.Positions[point]);
        min = Vector2.Min(min, position);
        max = Vector2.Max(max, position);
    }

    /** The outline is taken from the faces, not from the curves, so walls always fit to the caps. */
    private void CollectOutlines(PrimitivePart part, int edgeStart)
    {
        if (!Geometry.Attributes.TryGet<Vector3>(GeometryAttributeNames.Normal, AttributeDomain.Vertex, out var normals))
            return;

        _faceEdges.Clear();
        _wallEdges.Clear();
        var offsets = Geometry.PrimitiveVertexOffsets;
        for (var primitive = part.PrimitiveStart; primitive < part.PrimitiveStart + part.PrimitiveCount; primitive++)
        {
            var start = offsets[primitive];
            var end = offsets[primitive + 1];
            var isWall = MathF.Abs(normals.Values[start].Z) < 0.5f;
            if (!isWall)
                Faces.Add(primitive);

            for (var vertex = start; vertex < end; vertex++)
            {
                var next = vertex + 1 < end ? vertex + 1 : start;
                var a = Geometry.VertexPoints[vertex];
                var b = Geometry.VertexPoints[next];
                if (a == b)
                    continue;

                if (!isWall)
                {
                    _faceEdges.TryGetValue((a, b), out var count);
                    _faceEdges[(a, b)] = count + 1;
                }
                else if (Geometry.Positions[a].Z > 0.5f && Geometry.Positions[b].Z > 0.5f)
                {
                    // Walls run along the edge in the opposite direction
                    _wallEdges[(b, a)] = (next, vertex, primitive);
                }
            }
        }

        _edgeHeads.Clear();
        _nextWithSameStart.Clear();
        for (var faceIndex = Faces.Count - 1; faceIndex >= 0; faceIndex--)
        {
            var primitive = Faces[faceIndex];
            if (primitive < part.PrimitiveStart)
                break;

            for (var vertex = offsets[primitive]; vertex < offsets[primitive + 1]; vertex++)
            {
                var next = vertex + 1 < offsets[primitive + 1] ? vertex + 1 : offsets[primitive];
                var a = Geometry.VertexPoints[vertex];
                var b = Geometry.VertexPoints[next];
                if (a == b || !TakeOutlineEdge(a, b))
                    continue;

                var isKnown = _wallEdges.TryGetValue((a, b), out var wall);
                var source = isKnown ? wall : (vertex, next, primitive);
                var direction = Vector2.Normalize(ToSection(Geometry.Positions[b] - Geometry.Positions[a]));
                var outward = float.IsNaN(direction.X) ? Vector2.UnitX : new Vector2(direction.Y, -direction.X);
                _loopEdges.Add(new Edge(a, b, source.Item1, source.Item2, source.Item3,
                                        isKnown ? ToSection(normals.Values[source.Item1]) : outward,
                                        isKnown ? ToSection(normals.Values[source.Item2]) : outward, 0, 1));
                _nextWithSameStart.Add(_edgeHeads.TryGetValue(a, out var head) ? head : -1);
                _edgeHeads[a] = _loopEdges.Count - 1;
            }
        }

        OrderLoops(edgeStart);
        _loopEdges.Clear();
    }

    /** Edges between two faces appear once in each direction and cancel each other out. */
    private bool TakeOutlineEdge(int a, int b)
    {
        if (!_faceEdges.TryGetValue((a, b), out var count) || count <= 0)
            return false;

        _faceEdges.TryGetValue((b, a), out var oppositeCount);
        if (count <= oppositeCount)
            return false;

        _faceEdges[(a, b)] = count - 1;
        return true;
    }

    /** Appends the collected edges outline by outline, with U running from 0 to 1 around each. */
    private void OrderLoops(int edgeStart)
    {
        for (var first = 0; first < _loopEdges.Count; first++)
        {
            if (_loopEdges[first].PointA < 0)
                continue;

            var loopStart = Edges.Count;
            var index = first;
            while (index >= 0)
            {
                var edge = _loopEdges[index];
                Edges.Add(edge);
                _loopEdges[index] = edge with { PointA = -1 };

                index = _edgeHeads.TryGetValue(edge.PointB, out var next) ? next : -1;
                while (index >= 0 && _loopEdges[index].PointA < 0)
                    index = _nextWithSameStart[index];
            }

            SetTextureCoordinates(loopStart);
        }
    }

    private void SetTextureCoordinates(int start)
    {
        var total = 0f;
        for (var index = start; index < Edges.Count; index++)
            total += GetLength(Edges[index]);

        var walked = 0f;
        for (var index = start; index < Edges.Count; index++)
        {
            var from = walked;
            walked += GetLength(Edges[index]);
            Edges[index] = Edges[index] with
                               {
                                   UA = total > 0 ? from / total : 0,
                                   UB = index == Edges.Count - 1 || total <= 0 ? 1 : walked / total,
                               };
        }
    }

    private void CollectOpenChains(PrimitivePart part, int primitiveOffset)
    {
        var smoothCos = _settings.FlatShading ? 2 : MathF.Cos(_settings.SmoothAngleDeg * MathF.PI / 180);
        for (var index = 0; index < part.PrimitiveCount; index++)
        {
            var primitive = primitiveOffset + part.PrimitiveStart + index;
            var vertexStart = Geometry.PrimitiveVertexOffsets[primitive];
            var vertexEnd = Geometry.PrimitiveVertexOffsets[primitive + 1];
            var chainStart = Edges.Count;
            for (var vertex = vertexStart; vertex < vertexEnd - 1; vertex++)
            {
                var pointA = Geometry.VertexPoints[vertex];
                var pointB = Geometry.VertexPoints[vertex + 1];
                var direction = ToSection(Geometry.Positions[pointB] - Geometry.Positions[pointA]);
                if (direction.LengthSquared() <= MinDistanceSquared)
                    continue;

                direction = Vector2.Normalize(direction);
                var outward = new Vector2(direction.Y, -direction.X);
                Edges.Add(new Edge(pointA, pointB, vertex, vertex + 1, primitive, outward, outward, 0, 1));
            }

            if (Edges.Count == chainStart)
                continue;

            for (var edge = chainStart; edge < Edges.Count - 1; edge++)
            {
                var before = Edges[edge].NormalB;
                var after = Edges[edge + 1].NormalB;
                if (Vector2.Dot(before, after) < smoothCos || Vector2.Dot(before, after) < -0.999f)
                    continue;

                var average = Vector2.Normalize(before + after);
                Edges[edge] = Edges[edge] with { NormalB = average };
                Edges[edge + 1] = Edges[edge + 1] with { NormalA = average };
            }

            SetTextureCoordinates(chainStart);
            OpenChains.Add((chainStart, Edges.Count - chainStart));
        }
    }

    private float GetLength(in Edge edge) => Vector2.Distance(ToSection(Geometry.Positions[edge.PointA]), ToSection(Geometry.Positions[edge.PointB]));

    private static Vector2 ToSection(Vector3 position) => new(position.X, position.Y);

    private const float MinDistanceSquared = 1e-12f;

    private static readonly string[] _handleAttributes = [GeometryAttributeNames.HandleIn, GeometryAttributeNames.HandleOut];

    private Geometry? _source;
    private int _sourceVersion;
    private Settings _settings;
    private bool _isCollected;
    private (bool IsClipped, Vector2 Center, Vector2 Normal) _clip;

    /** Closed curves as an area at height 1 with walls below, and open curves as polylines. The Id of their parts is the source part. */
    private readonly Geometry _filled = new();
    private readonly Geometry _open = new();
    private readonly CurveSolidBuilder _builder = new();
    private readonly GeometryPlaneCut _filledCut = new() { SplitsTouchingFaces = true };
    private readonly GeometryPlaneCut _openCut = new();
    private readonly GeometryCombiner _combiner = new();
    private readonly List<Geometry> _combined = [];

    private readonly GeometryCurveSamples _samples = new();
    private readonly List<Vector3> _flattened = [];
    private readonly List<int> _flattenedSamples = [];
    private readonly List<Vector3> _openPositions = [];
    private readonly List<int> _openSamples = [];
    private readonly List<(int Start, int Source)> _openPrimitives = [];
    private readonly List<PrimitivePart> _openParts = [];
    private readonly GeometryAttributeStencil _pointStencil = new();
    private readonly GeometryAttributeStencil _vertexStencil = new();
    private readonly GeometryAttributeStencil _primitiveStencil = new();

    private Vector2[] _partExtents = [];
    private int[] _pointSections = [];
    private readonly Dictionary<(int, int), int> _faceEdges = [];
    private readonly Dictionary<(int, int), (int VertexA, int VertexB, int Primitive)> _wallEdges = [];
    private readonly List<Edge> _loopEdges = [];
    private readonly Dictionary<int, int> _edgeHeads = [];
    private readonly List<int> _nextWithSameStart = [];
}
