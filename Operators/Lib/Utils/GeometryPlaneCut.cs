#nullable enable
using System;
using System.Collections.Generic;
using System.Numerics;
using T3.Core.DataTypes;
using T3.Core.Utils.Splines;

namespace Lib.Utils;

/// <summary>
/// Removes everything on one side of a plane. Polygons and curves that cross it are cut there, and their attributes are
/// interpolated. The openings are not filled, see <see cref="GeometryCutFill"/>, and closed curves end up open. Reuse one
/// per op and plane; it keeps its buffers.
/// </summary>
internal sealed class GeometryPlaneCut
{
    /// <summary>The smallest distance that is safe from rounding errors at the size of the geometry.</summary>
    public static float GetTolerance(Geometry geometry, Vector3 center)
    {
        var maxLengthSquared = 0f;
        foreach (var position in geometry.Positions)
            maxLengthSquared = MathF.Max(maxLengthSquared, position.LengthSquared());

        return (MathF.Sqrt(maxLengthSquared) + center.Length()) * 1e-6f;
    }

    /// <summary>
    /// Also cuts a face into pieces if one of its corners or edges touches the plane, e.g. a U whose inner edge lies on it.
    /// Otherwise its arms stay one polygon, joined without a width, and the opening gets an outline that touches itself, which
    /// can't be filled correctly.
    /// </summary>
    public bool SplitsTouchingFaces { get; init; }

    /// <summary>Whether a point of the source was close enough to the plane to count as lying on it. Valid after <see cref="Apply"/>.</summary>
    public bool IsSourcePointOnPlane(int sourcePoint) => _heights[sourcePoint] == 0;

    /// <summary>
    /// The source point of a point of the cut geometry, or -1 for a new one on the cut. Only valid while
    /// <see cref="Apply"/> didn't return the source itself.
    /// </summary>
    public int GetSourcePoint(int point) => point < _keptPointCount ? _pointSources[point] : -1;

    /// <param name="normal">Points to the side that is kept. Must be normalized.</param>
    /// <param name="tolerance">Points this close to the plane count as lying on it and are kept.</param>
    /// <returns>The source if there is nothing to cut, otherwise this object's own geometry, which the next call overwrites.</returns>
    public Geometry Apply(Geometry source, Vector3 center, Vector3 normal, float tolerance)
    {
        _source = source;
        _normal = normal;
        _tolerance = tolerance;
        if (!CollectHeights(center) && !source.HasCurves())
            return source;

        CollectHandles();
        _vertexPoints.Clear();
        _vertexStencil.Clear();
        _primitiveStencil.Clear();
        _offsets.Clear();
        _outputPrimitives.Clear();
        _newPoints.Clear();
        _edgePoints.Clear();
        _isChanged = false;
        if (_primitiveStarts.Length < source.PrimitiveCount + 1)
            _primitiveStarts = new int[source.PrimitiveCount + 1];

        for (var primitive = 0; primitive < source.PrimitiveCount; primitive++)
        {
            _primitiveStarts[primitive] = _outputPrimitives.Count;
            if (source.PrimitiveKind[primitive] == PrimitiveKinds.Polygon)
                AddPolygon(primitive);
            else
                AddCurve(primitive);
        }

        _primitiveStarts[source.PrimitiveCount] = _outputPrimitives.Count;
        if (!_isChanged && !_hasPointsBehind)
            return source;

        AddPoints();
        WriteTopology();
        WriteAttributes();
        return _output;
    }

    /** Points on the plane get exactly 0. Returns whether any point is on the removed side. */
    private bool CollectHeights(Vector3 center)
    {
        var pointCount = _source.PointCount;
        if (_heights.Length < pointCount)
        {
            _heights = new float[pointCount];
            _pointMap = new int[pointCount];
        }

        _hasPointsBehind = false;
        for (var point = 0; point < pointCount; point++)
        {
            var height = Vector3.Dot(_source.Positions[point] - center, _normal);
            _heights[point] = MathF.Abs(height) <= _tolerance ? 0 : height;
            _hasPointsBehind |= _heights[point] < 0;
        }

        return _hasPointsBehind;
    }

    private void CollectHandles()
    {
        var attributes = _source.Attributes;
        _handlesIn = attributes.TryGet<Vector3>(GeometryAttributeNames.HandleIn, AttributeDomain.Point, out var handlesIn) ? handlesIn.Values : null;
        _handlesOut = attributes.TryGet<Vector3>(GeometryAttributeNames.HandleOut, AttributeDomain.Point, out var handlesOut) ? handlesOut.Values : null;
    }

    #region polygons
    private void AddPolygon(int primitive)
    {
        var start = _source.PrimitiveVertexOffsets[primitive];
        var end = _source.PrimitiveVertexOffsets[primitive + 1];
        _corners.Clear();
        for (var vertex = start; vertex < end; vertex++)
            _corners.Add(vertex);

        var side = Classify(out var crossings);
        if (side == Sides.OnPlane)
        {
            // A face that looks to the kept side closes something that was removed, so it goes too
            var isLeftOver = _hasPointsBehind
                             && Vector3.Dot(PolygonTriangulator.GetFaceNormal(_source.Positions, _source.VertexPoints, start, end), _normal) > 0;
            side = isLeftOver ? Sides.Removed : Sides.Kept;
        }

        switch (side)
        {
            case Sides.Kept:
                BeginPrimitive(primitive, isClosed: true);
                foreach (var vertex in _corners)
                    AddSourceVertex(vertex);

                return;

            case Sides.Removed:
                _isChanged = true;
                return;
        }

        _isChanged = true;
        if (crossings <= 2 && !(SplitsTouchingFaces && TouchesPlaneBetweenCrossings()))
        {
            AddClipped(primitive);
            return;
        }

        // Cutting a notched face or one with a slit to its hole leaves several pieces, so it is cut as triangles
        if (!_triangulator.TryDelaunay(_source.Positions, _source.VertexPoints, start, end))
            _triangulator.Fan(end - start);

        foreach (var triangle in _triangulator.Triangles)
        {
            _corners.Clear();
            _corners.Add(start + triangle.X);
            _corners.Add(start + triangle.Y);
            _corners.Add(start + triangle.Z);
            if (Classify(out _) is Sides.Kept or Sides.Both)
                AddClipped(primitive);
        }
    }

    /** Faces that only touch the plane from behind are removed. */
    private Sides Classify(out int crossings)
    {
        crossings = 0;
        var hasFront = false;
        var hasBack = false;
        var previousSign = 0;
        var firstSign = 0;
        foreach (var vertex in _corners)
        {
            var sign = MathF.Sign(GetHeight(vertex));
            if (sign == 0)
                continue;

            hasFront |= sign > 0;
            hasBack |= sign < 0;
            if (previousSign != 0 && previousSign != sign)
                crossings++;

            if (firstSign == 0)
                firstSign = sign;

            previousSign = sign;
        }

        if (previousSign != firstSign)
            crossings++;

        return hasFront ? hasBack ? Sides.Both : Sides.Kept
               : hasBack ? Sides.Removed
               : Sides.OnPlane;
    }

    private void AddClipped(int primitive)
    {
        BeginPrimitive(primitive, isClosed: true);
        for (var corner = 0; corner < _corners.Count; corner++)
        {
            var current = _corners[corner];
            var next = _corners[(corner + 1) % _corners.Count];
            if (GetHeight(current) > 0 || (GetHeight(current) == 0 && TouchesFront(corner)))
                AddSourceVertex(current);

            if (!PlaneCrossing.IsStrict(GetHeight(current), GetHeight(next), 0))
                continue;

            var fraction = PlaneCrossing.GetFraction(GetHeight(current), GetHeight(next));
            _vertexPoints.Add(~GetEdgePoint(_source.VertexPoints[current], _source.VertexPoints[next]));
            _vertexStencil.Begin();
            _vertexStencil.Push(current, 1 - fraction);
            _vertexStencil.Push(next, fraction);
        }
    }

    /** A corner on the plane between two removed ones isn't part of the kept piece. */
    private bool TouchesFront(int corner)
    {
        return FindSign(corner, 1) > 0 || FindSign(corner, -1) > 0;
    }

    /** Only possible on concave faces: a corner touches the plane from one side, or a whole edge lies on it. */
    private bool TouchesPlaneBetweenCrossings()
    {
        for (var corner = 0; corner < _corners.Count; corner++)
        {
            if (GetHeight(_corners[corner]) == 0
                && (GetHeight(_corners[(corner + 1) % _corners.Count]) == 0 || FindSign(corner, 1) == FindSign(corner, -1)))
                return true;
        }

        return false;
    }

    /** The side of the next corner in a direction that isn't on the plane itself. */
    private int FindSign(int corner, int step)
    {
        for (var offset = 1; offset < _corners.Count; offset++)
        {
            var index = (corner + offset * step + _corners.Count) % _corners.Count;
            var sign = MathF.Sign(GetHeight(_corners[index]));
            if (sign != 0)
                return sign;
        }

        return 0;
    }

    /** Neighboring faces get the same point, so the surface stays connected. */
    private int GetEdgePoint(int a, int b)
    {
        if (a > b)
            (a, b) = (b, a);

        if (_edgePoints.TryGetValue((a, b), out var index))
            return index;

        var fraction = PlaneCrossing.GetFraction(_heights[a], _heights[b]);
        index = _newPoints.Count;
        _newPoints.Add(new NewPoint(Vector3.Lerp(_source.Positions[a], _source.Positions[b], fraction), a, b, fraction, Vector3.Zero, Vector3.Zero));
        _edgePoints[(a, b)] = index;
        return index;
    }

    private float GetHeight(int vertex) => _heights[_source.VertexPoints[vertex]];
    #endregion

    #region curves
    /** Splits the curve where it crosses the plane and keeps each connected run of pieces in front as a curve. */
    private void AddCurve(int primitive)
    {
        var start = _source.PrimitiveVertexOffsets[primitive];
        var vertexCount = _source.PrimitiveVertexOffsets[primitive + 1] - start;
        var isClosed = _source.PrimitiveClosed[primitive];
        var segmentCount = vertexCount < 2 ? 0 : isClosed ? vertexCount : vertexCount - 1;
        _pieces.Clear();
        for (var segment = 0; segment < segmentCount; segment++)
            AddPieces(start + segment, start + (segment + 1) % vertexCount);

        var hasFront = false;
        var hasBack = false;
        var firstGap = -1;
        for (var index = 0; index < _pieces.Count; index++)
        {
            hasFront |= _pieces[index].Side > 0;
            hasBack |= _pieces[index].Side < 0;
            if (_pieces[index].Side <= 0 && firstGap < 0)
                firstGap = index;
        }

        // Without a segment, a single point decides. A curve that lies on the plane as a whole is kept.
        if (_pieces.Count == 0 && vertexCount > 0)
            hasBack = GetHeight(start) < 0;

        if (firstGap < 0 && !hasBack || !hasFront && !hasBack)
        {
            BeginPrimitive(primitive, isClosed);
            for (var vertex = start; vertex < start + vertexCount; vertex++)
                AddSourceVertex(vertex);

            return;
        }

        _isChanged = true;
        if (!hasFront)
            return;

        // A closed curve can run across its first point, so it is walked from a gap on
        var offset = isClosed ? firstGap : 0;
        var isRunning = false;
        for (var step = 0; step < _pieces.Count; step++)
        {
            var piece = _pieces[(offset + step) % _pieces.Count];
            if (piece.Side <= 0)
            {
                if (isRunning)
                    EndRun();

                isRunning = false;
                continue;
            }

            if (!isRunning)
            {
                BeginPrimitive(primitive, isClosed: false);
                _runHandleIn = Vector3.Zero;
            }

            isRunning = true;
            AddCurvePoint(piece, atEnd: false, _runHandleIn, piece.Control1 - piece.Start);
            _runHandleIn = piece.Control2 - piece.End;
            _lastPiece = piece;
        }

        if (isRunning)
            EndRun();
    }

    private void EndRun() => AddCurvePoint(_lastPiece, atEnd: true, _runHandleIn, Vector3.Zero);

    private void AddCurvePoint(in Piece piece, bool atEnd, Vector3 handleIn, Vector3 handleOut)
    {
        var fraction = atEnd ? piece.EndFraction : piece.StartFraction;
        _vertexPoints.Add(~_newPoints.Count);
        _newPoints.Add(new NewPoint(atEnd ? piece.End : piece.Start, _source.VertexPoints[piece.VertexA], _source.VertexPoints[piece.VertexB], fraction,
                                    handleIn, handleOut));
        _vertexStencil.Begin();
        _vertexStencil.Push(piece.VertexA, 1 - fraction);
        _vertexStencil.Push(piece.VertexB, fraction);
    }

    /** Splits the segment between two vertices at the plane. */
    private void AddPieces(int vertexA, int vertexB)
    {
        var a = _source.VertexPoints[vertexA];
        var b = _source.VertexPoints[vertexB];
        var p0 = _source.Positions[a];
        var p3 = _source.Positions[b];

        // Without handles, a third of the way makes the parameter linear
        var p1 = _handlesOut != null ? p0 + _handlesOut[a] : Vector3.Lerp(p0, p3, 1 / 3f);
        var p2 = _handlesIn != null ? p3 + _handlesIn[b] : Vector3.Lerp(p0, p3, 2 / 3f);
        var h0 = _heights[a];
        var h3 = _heights[b];
        var h1 = GetHandleHeight(h0, p1 - p0);
        var h2 = GetHandleHeight(h3, p2 - p3);

        _fractions.Clear();
        _fractions.Add(0);
        AddCrossings(h0, h1, h2, h3);
        _fractions.Add(1);
        for (var index = 0; index + 1 < _fractions.Count; index++)
        {
            var from = _fractions[index];
            var to = _fractions[index + 1];
            var height = GetLargestHeight(h0, h1, h2, h3, from, to);
            var side = MathF.Abs(height) <= _tolerance ? 0 : MathF.Sign(height);
            var pieceStart = from <= 0 ? p0 : Bezier.GetPoint(p0, p1, p2, p3, from);
            var pieceEnd = to >= 1 ? p3 : Bezier.GetPoint(p0, p1, p2, p3, to);
            var third = (to - from) / 3;
            _pieces.Add(new Piece(vertexA, vertexB, from, to, side, pieceStart,
                                  pieceStart + Bezier.GetFirstDerivative(p0, p1, p2, p3, from) * third,
                                  pieceEnd - Bezier.GetFirstDerivative(p0, p1, p2, p3, to) * third, pieceEnd));
        }
    }

    private float GetHandleHeight(float pointHeight, Vector3 handle)
    {
        var height = pointHeight + Vector3.Dot(handle, _normal);
        return MathF.Abs(height) <= _tolerance ? 0 : height;
    }

    /** Between its extremes the height only rises or falls, so each of these ranges has at most one crossing. */
    private void AddCrossings(float h0, float h1, float h2, float h3)
    {
        // The derivative of the height is a * t^2 + b * t + c, apart from a factor of 3
        double a = -h0 + 3 * h1 - 3 * h2 + h3;
        double b = 2 * (h0 - 2 * h1 + h2);
        double c = h1 - h0;
        double first = 1, second = 1;
        if (Math.Abs(a) < 1e-12)
        {
            if (Math.Abs(b) > 1e-12)
                first = -c / b;
        }
        else if (b * b - 4 * a * c is var discriminant and > 0)
        {
            var root = Math.Sqrt(discriminant);
            first = (-b - root) / (2 * a);
            second = (-b + root) / (2 * a);
            if (first > second)
                (first, second) = (second, first);
        }

        first = Math.Clamp(first, 0, 1);
        second = Math.Clamp(second, first, 1);
        AddCrossing(h0, h1, h2, h3, 0, first);
        AddCrossing(h0, h1, h2, h3, first, second);
        AddCrossing(h0, h1, h2, h3, second, 1);
    }

    private void AddCrossing(float h0, float h1, float h2, float h3, double from, double to)
    {
        var fromHeight = GetSegmentHeight(h0, h1, h2, h3, from);
        if (!PlaneCrossing.IsStrict((float)fromHeight, (float)GetSegmentHeight(h0, h1, h2, h3, to), _tolerance))
            return;

        for (var iteration = 0; iteration < 48; iteration++)
        {
            var middle = (from + to) * 0.5;
            if (GetSegmentHeight(h0, h1, h2, h3, middle) > 0 == fromHeight > 0)
                from = middle;
            else
                to = middle;
        }

        _fractions.Add((float)((from + to) * 0.5));
    }

    private static double GetSegmentHeight(float h0, float h1, float h2, float h3, double t)
    {
        var s = 1 - t;
        return s * s * s * h0 + 3 * s * s * t * h1 + 3 * s * t * t * h2 + t * t * t * h3;
    }

    /** By magnitude, so a piece that starts and ends on the plane still finds its side. */
    private static float GetLargestHeight(float h0, float h1, float h2, float h3, float from, float to)
    {
        var largest = 0.0;
        for (var step = 1; step < 8; step++)
        {
            var height = GetSegmentHeight(h0, h1, h2, h3, from + (to - from) * step / 8.0);
            if (Math.Abs(height) > Math.Abs(largest))
                largest = height;
        }

        return (float)largest;
    }
    #endregion

    private void BeginPrimitive(int primitive, bool isClosed)
    {
        _outputPrimitives.Add((primitive, isClosed));
        _offsets.Add(_vertexPoints.Count);
        _primitiveStencil.AddCopy(primitive);
    }

    private void AddSourceVertex(int vertex)
    {
        _vertexPoints.Add(_source.VertexPoints[vertex]);
        _vertexStencil.AddCopy(vertex);
    }

    /** Remaining points keep their order, followed by the ones on the cuts. Loose points in front stay too. */
    private void AddPoints()
    {
        const int unused = -1;
        const int used = 0;
        var pointCount = _source.PointCount;
        Array.Fill(_pointMap, used, 0, pointCount);
        foreach (var point in _source.VertexPoints)
            _pointMap[point] = unused;

        for (var point = 0; point < pointCount; point++)
        {
            if (_pointMap[point] == used && _heights[point] < 0)
                _pointMap[point] = unused;
        }

        foreach (var point in _vertexPoints)
        {
            if (point >= 0)
                _pointMap[point] = used;
        }

        _pointStencil.Clear();
        _pointSources.Clear();
        for (var point = 0; point < pointCount; point++)
        {
            if (_pointMap[point] == unused)
                continue;

            _pointMap[point] = _pointSources.Count;
            _pointSources.Add(point);
            _pointStencil.AddCopy(point);
        }

        _keptPointCount = _pointSources.Count;
        foreach (var point in _newPoints)
        {
            _pointSources.Add(NoSource);
            _pointStencil.Begin();
            _pointStencil.Push(point.A, 1 - point.Fraction);
            _pointStencil.Push(point.B, point.Fraction);
        }
    }

    private void WriteTopology()
    {
        _output.Resize(_pointSources.Count, _outputPrimitives.Count, _vertexPoints.Count);
        for (var index = 0; index < _pointSources.Count; index++)
            _output.Positions[index] = index < _keptPointCount ? _source.Positions[_pointSources[index]] : _newPoints[index - _keptPointCount].Position;

        for (var index = 0; index < _vertexPoints.Count; index++)
        {
            var point = _vertexPoints[index];
            _output.VertexPoints[index] = point >= 0 ? _pointMap[point] : _keptPointCount + ~point;
        }

        for (var index = 0; index < _outputPrimitives.Count; index++)
        {
            var (primitive, isClosed) = _outputPrimitives[index];
            _output.PrimitiveVertexOffsets[index] = _offsets[index];
            _output.PrimitiveKind[index] = _source.PrimitiveKind[primitive];
            _output.PrimitiveClosed[index] = isClosed;
        }

        _output.PrimitiveVertexOffsets[_outputPrimitives.Count] = _vertexPoints.Count;
        WriteParts();
        _output.InvalidateTopologyCaches();
    }

    /** Parts that were behind the plane are removed. */
    private void WriteParts()
    {
        _parts.Clear();
        _partStencil.Clear();
        for (var index = 0; index < _source.Parts.Length; index++)
        {
            var part = _source.Parts[index];
            var start = _primitiveStarts[part.PrimitiveStart];
            var count = _primitiveStarts[part.PrimitiveStart + part.PrimitiveCount] - start;
            if (count == 0 && part.PrimitiveCount > 0)
                continue;

            _parts.Add(part with { PrimitiveStart = start, PrimitiveCount = count });
            _partStencil.AddCopy(index);
        }

        if (_output.Parts.Length != _parts.Count)
            _output.Parts = new PrimitivePart[_parts.Count];

        _parts.CopyTo(_output.Parts);
    }

    private void WriteAttributes()
    {
        GeometryAttributeCleanup.RemoveStale(_output.Attributes, _source.Attributes);
        _pointStencil.Apply(_source.Attributes, _output.Attributes, AttributeDomain.Point);
        _vertexStencil.Apply(_source.Attributes, _output.Attributes, AttributeDomain.Vertex);
        _primitiveStencil.Apply(_source.Attributes, _output.Attributes, AttributeDomain.Primitive);
        _partStencil.Apply(_source.Attributes, _output.Attributes, AttributeDomain.Part);
        _edges.Carry(_source, _output, _pointSources);

        // Splitting a segment shortens its handles
        _output.Attributes.TryGet<Vector3>(GeometryAttributeNames.HandleIn, AttributeDomain.Point, out var handlesIn);
        _output.Attributes.TryGet<Vector3>(GeometryAttributeNames.HandleOut, AttributeDomain.Point, out var handlesOut);
        for (var index = 0; index < _newPoints.Count; index++)
        {
            if (handlesIn != null)
                handlesIn.Values[_keptPointCount + index] = _newPoints[index].HandleIn;

            if (handlesOut != null)
                handlesOut.Values[_keptPointCount + index] = _newPoints[index].HandleOut;
        }
    }

    private enum Sides
    {
        Kept,
        Removed,
        Both,
        OnPlane,
    }

    /// <param name="A">Source point at Fraction 0.</param>
    /// <param name="B">Source point at Fraction 1.</param>
    private readonly record struct NewPoint(Vector3 Position, int A, int B, float Fraction, Vector3 HandleIn, Vector3 HandleOut);

    /// <summary>A part of a curve segment that lies on one side of the plane.</summary>
    /// <param name="Side">1 in front, -1 behind, 0 on the plane.</param>
    private readonly record struct Piece(int VertexA, int VertexB, float StartFraction, float EndFraction, int Side,
                                         Vector3 Start, Vector3 Control1, Vector3 Control2, Vector3 End);

    /** Matches no point, so edges at a cut don't take over edge attributes. */
    private const int NoSource = int.MaxValue;

    private Geometry _source = null!;
    private Vector3 _normal;
    private float _tolerance;
    private bool _hasPointsBehind;
    private bool _isChanged;
    private Vector3[]? _handlesIn;
    private Vector3[]? _handlesOut;

    /** Per source point: the distance from the plane, and the index in the output. */
    private float[] _heights = [];
    private int[] _pointMap = [];

    /** Per source primitive: the first output primitive made from it, followed by their total count. */
    private int[] _primitiveStarts = [];

    /** Per output vertex: its source point, or ~index of a new one. */
    private readonly List<int> _vertexPoints = [];
    private readonly List<int> _offsets = [];
    private readonly List<(int Source, bool IsClosed)> _outputPrimitives = [];
    private readonly List<NewPoint> _newPoints = [];
    private readonly List<int> _pointSources = [];
    private int _keptPointCount;

    private readonly List<int> _corners = [];
    private readonly Dictionary<(int, int), int> _edgePoints = [];
    private readonly List<Piece> _pieces = [];
    private readonly List<float> _fractions = [];
    private Piece _lastPiece;
    private Vector3 _runHandleIn;

    private readonly List<PrimitivePart> _parts = [];
    private readonly PolygonTriangulator _triangulator = new();
    private readonly GeometryAttributeStencil _pointStencil = new();
    private readonly GeometryAttributeStencil _vertexStencil = new();
    private readonly GeometryAttributeStencil _primitiveStencil = new();
    private readonly GeometryAttributeStencil _partStencil = new();
    private readonly GeometryEdgeCarrier _edges = new();
    private readonly Geometry _output = new();
}
