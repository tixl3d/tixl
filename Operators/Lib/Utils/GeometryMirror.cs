#nullable enable
using System;
using System.Collections.Generic;
using System.Numerics;
using T3.Core.DataTypes;

namespace Lib.Utils;

/// <summary>
/// Mirrors a geometry at one plane. Mirrored polygons and curves are reversed, so polygons still face outwards. With
/// merging, both halves share the points on the plane, which closes the surface. Reuse one per op and plane; it keeps
/// its buffers.
///
/// The lists hold, per output element, the index of its source element, or ~index if it is mirrored.
/// </summary>
internal sealed class GeometryMirror
{
    /// <param name="Normal">Must be normalized.</param>
    /// <param name="MergeDistance">Points this close to the plane are moved onto it and shared. Negative doesn't merge.</param>
    /// <param name="MirroredAttribute">Name for a primitive attribute that is 1 on the mirrored primitives, or empty.</param>
    public readonly record struct Settings(Vector3 Center, Vector3 Normal, bool KeepOriginal, float MergeDistance, string MirroredAttribute)
    {
        public bool Merges => KeepOriginal && MergeDistance >= 0;
    }

    /// <returns>This object's own geometry, which the next call overwrites.</returns>
    public Geometry Apply(Geometry source, in Settings settings)
    {
        _source = source;
        _settings = settings;
        CollectPoints();
        CollectHandles();

        _points.Clear();
        _vertices.Clear();
        _vertexPoints.Clear();
        _primitives.Clear();
        _offsets.Clear();
        _isClosed.Clear();
        _parts.Clear();
        _partSources.Clear();
        _seamEnds.Clear();

        AddPrimitives();
        AddPoints();
        WriteTopology();
        WriteAttributes();
        return _output;
    }

    /** Finds the points on the plane and those that belong to curves, or to nothing. */
    private void CollectPoints()
    {
        var pointCount = _source.PointCount;
        if (_heights.Length < pointCount)
        {
            _heights = new float[pointCount];
            _isUsed = new bool[pointCount];
            _isOnCurve = new bool[pointCount];
            _originalPoints = new int[pointCount];
            _mirroredPoints = new int[pointCount];
        }

        for (var point = 0; point < pointCount; point++)
            _heights[point] = Vector3.Dot(_source.Positions[point] - _settings.Center, _settings.Normal);

        Array.Clear(_isUsed, 0, pointCount);
        Array.Clear(_isOnCurve, 0, pointCount);
        for (var primitive = 0; primitive < _source.PrimitiveCount; primitive++)
        {
            var isCurve = _source.PrimitiveKind[primitive] == PrimitiveKinds.Curve;
            for (var vertex = _source.PrimitiveVertexOffsets[primitive]; vertex < _source.PrimitiveVertexOffsets[primitive + 1]; vertex++)
            {
                var point = _source.VertexPoints[vertex];
                _isUsed[point] = true;
                _isOnCurve[point] |= isCurve;
            }
        }
    }

    private void CollectHandles()
    {
        _handlesIn = _source.Attributes.TryGet<Vector3>(GeometryAttributeNames.HandleIn, AttributeDomain.Point, out var handlesIn) ? handlesIn.Values : null;
        _handlesOut = _source.Attributes.TryGet<Vector3>(GeometryAttributeNames.HandleOut, AttributeDomain.Point, out var handlesOut) ? handlesOut.Values : null;
    }

    private bool IsOnPlane(int point) => _settings.Merges && MathF.Abs(_heights[point]) <= _settings.MergeDistance;

    /** A curve point has a handle to each side, which the reversed copy swaps, so only joined ends can share it. */
    private bool IsShared(int point) => IsOnPlane(point) && !_isOnCurve[point];

    #region primitives
    /** Halves that touch become one part. Other mirrored parts follow behind all original ones, so those keep their index. */
    private void AddPrimitives()
    {
        var parts = _source.Parts;
        if (parts.Length == 0)
        {
            AddOriginals(0, _source.PrimitiveCount);
            AddMirrored(0, _source.PrimitiveCount);
            return;
        }

        for (var index = 0; index < parts.Length; index++)
        {
            var part = parts[index];
            var isJoined = IsJoined(part);
            if (!_settings.KeepOriginal && !isJoined)
                continue;

            var start = _primitives.Count;
            AddOriginals(part.PrimitiveStart, part.PrimitiveStart + part.PrimitiveCount);
            if (isJoined)
                AddMirrored(part.PrimitiveStart, part.PrimitiveStart + part.PrimitiveCount);

            var pivot = isJoined ? part.Pivot - _settings.Normal * Vector3.Dot(part.Pivot - _settings.Center, _settings.Normal) : part.Pivot;
            _parts.Add(part with { PrimitiveStart = start, PrimitiveCount = _primitives.Count - start, Pivot = pivot });
            _partSources.Add(index);
        }

        for (var index = 0; index < parts.Length; index++)
        {
            var part = parts[index];
            if (IsJoined(part))
                continue;

            var start = _primitives.Count;
            AddMirrored(part.PrimitiveStart, part.PrimitiveStart + part.PrimitiveCount);
            if (_primitives.Count == start)
                continue;

            // The seed index stays, so random variations per part are symmetrical too
            var id = _settings.KeepOriginal ? _parts.Count : part.Id;
            _parts.Add(new PrimitivePart(start, _primitives.Count - start, MirrorPosition(part.Pivot), id, part.SeedIndex));
            _partSources.Add(~index);
        }

        AddPrimitivesWithoutPart(parts);
    }

    private void AddPrimitivesWithoutPart(PrimitivePart[] parts)
    {
        _hasPart.Clear();
        for (var primitive = 0; primitive < _source.PrimitiveCount; primitive++)
            _hasPart.Add(false);

        foreach (var part in parts)
        {
            for (var primitive = part.PrimitiveStart; primitive < part.PrimitiveStart + part.PrimitiveCount; primitive++)
                _hasPart[primitive] = true;
        }

        for (var primitive = 0; primitive < _source.PrimitiveCount; primitive++)
        {
            if (_hasPart[primitive])
                continue;

            AddOriginals(primitive, primitive + 1);
            AddMirrored(primitive, primitive + 1);
        }
    }

    /** Whether the part and its copy will share points. */
    private bool IsJoined(PrimitivePart part)
    {
        if (!_settings.Merges)
            return false;

        for (var primitive = part.PrimitiveStart; primitive < part.PrimitiveStart + part.PrimitiveCount; primitive++)
        {
            if (IsFlat(primitive))
                continue;

            if (_source.PrimitiveKind[primitive] == PrimitiveKinds.Curve)
            {
                GetJoinedEnds(primitive, out var joinsStart, out var joinsEnd);
                if (joinsStart || joinsEnd)
                    return true;

                continue;
            }

            for (var vertex = _source.PrimitiveVertexOffsets[primitive]; vertex < _source.PrimitiveVertexOffsets[primitive + 1]; vertex++)
            {
                if (IsShared(_source.VertexPoints[vertex]))
                    return true;
            }
        }

        return false;
    }

    private void AddOriginals(int primitiveStart, int primitiveEnd)
    {
        if (!_settings.KeepOriginal)
            return;

        // Faces on the plane would end up inside of the closed surface. Without other faces they are the shape itself.
        var removesFlatPolygons = false;
        for (var primitive = primitiveStart; primitive < primitiveEnd && !removesFlatPolygons; primitive++)
            removesFlatPolygons = IsPolygon(primitive) && !IsFlat(primitive);

        for (var primitive = primitiveStart; primitive < primitiveEnd; primitive++)
        {
            if (removesFlatPolygons && IsPolygon(primitive) && IsFlat(primitive))
                continue;

            var start = _source.PrimitiveVertexOffsets[primitive];
            var end = _source.PrimitiveVertexOffsets[primitive + 1];
            GetJoinedEnds(primitive, out var joinsStart, out var joinsEnd);
            BeginPrimitive(primitive, _source.PrimitiveClosed[primitive] || (joinsStart && joinsEnd));

            // The copy of a joined curve runs towards its start, or away from its end
            if (joinsStart && !joinsEnd)
            {
                for (var vertex = end - 1; vertex > start; vertex--)
                    AddMirroredVertex(vertex);
            }

            for (var vertex = start; vertex < end; vertex++)
            {
                _vertices.Add(vertex);
                _vertexPoints.Add(_source.VertexPoints[vertex]);
            }

            if (joinsEnd)
            {
                for (var vertex = end - 2; vertex >= (joinsStart ? start + 1 : start); vertex--)
                    AddMirroredVertex(vertex);
            }

            if (joinsStart)
                _seamEnds.Add((_source.VertexPoints[start], true));

            if (joinsEnd)
                _seamEnds.Add((_source.VertexPoints[end - 1], false));
        }
    }

    private void AddMirrored(int primitiveStart, int primitiveEnd)
    {
        for (var primitive = primitiveStart; primitive < primitiveEnd; primitive++)
        {
            GetJoinedEnds(primitive, out var joinsStart, out var joinsEnd);
            if (joinsStart || joinsEnd || IsFlat(primitive))
                continue;

            var start = _source.PrimitiveVertexOffsets[primitive];
            var end = _source.PrimitiveVertexOffsets[primitive + 1];
            BeginPrimitive(~primitive, _source.PrimitiveClosed[primitive]);
            if (start == end)
                continue;

            // Closed shapes keep their first vertex, open curves run from their end to their start
            var keepsFirst = _source.PrimitiveClosed[primitive] || IsPolygon(primitive);
            if (keepsFirst)
                AddMirroredVertex(start);

            for (var vertex = end - 1; vertex >= (keepsFirst ? start + 1 : start); vertex--)
                AddMirroredVertex(vertex);
        }
    }

    private void BeginPrimitive(int primitive, bool isClosed)
    {
        _primitives.Add(primitive);
        _offsets.Add(_vertices.Count);
        _isClosed.Add(isClosed);
    }

    private void AddMirroredVertex(int vertex)
    {
        var point = _source.VertexPoints[vertex];
        _vertices.Add(~vertex);
        _vertexPoints.Add(IsShared(point) ? point : ~point);
    }

    private bool IsPolygon(int primitive) => _source.PrimitiveKind[primitive] == PrimitiveKinds.Polygon;

    /** An open curve that ends on the plane continues in its mirrored copy; if both ends do, it gets closed. */
    private void GetJoinedEnds(int primitive, out bool joinsStart, out bool joinsEnd)
    {
        joinsStart = false;
        joinsEnd = false;
        var start = _source.PrimitiveVertexOffsets[primitive];
        var end = _source.PrimitiveVertexOffsets[primitive + 1];
        if (IsPolygon(primitive) || _source.PrimitiveClosed[primitive] || end - start < 2 || IsFlat(primitive))
            return;

        joinsStart = IsOnPlane(_source.VertexPoints[start]);
        joinsEnd = IsOnPlane(_source.VertexPoints[end - 1]);
    }

    /** Whether a primitive lies on the plane, where it would be the same as its copy. */
    private bool IsFlat(int primitive)
    {
        if (!_settings.Merges)
            return false;

        var isCurve = !IsPolygon(primitive);
        for (var vertex = _source.PrimitiveVertexOffsets[primitive]; vertex < _source.PrimitiveVertexOffsets[primitive + 1]; vertex++)
        {
            var point = _source.VertexPoints[vertex];
            if (!IsOnPlane(point) || (isCurve && (LeavesPlane(_handlesIn, point) || LeavesPlane(_handlesOut, point))))
                return false;
        }

        return true;
    }

    private bool LeavesPlane(Vector3[]? handles, int point)
    {
        return handles != null && MathF.Abs(Vector3.Dot(handles[point], _settings.Normal)) > _settings.MergeDistance;
    }
    #endregion

    /** Points of removed faces are dropped, points that had no face to begin with are kept. */
    private void AddPoints()
    {
        var pointCount = _source.PointCount;
        for (var point = 0; point < pointCount; point++)
        {
            var isLoose = !_isUsed[point];
            _originalPoints[point] = isLoose && _settings.KeepOriginal ? 0 : -1;
            _mirroredPoints[point] = isLoose && !IsOnPlane(point) ? 0 : -1;
        }

        foreach (var point in _vertexPoints)
        {
            if (point >= 0)
                _originalPoints[point] = 0;
            else
                _mirroredPoints[~point] = 0;
        }

        for (var point = 0; point < pointCount; point++)
        {
            if (_originalPoints[point] < 0)
                continue;

            _originalPoints[point] = _points.Count;
            _points.Add(point);
        }

        for (var point = 0; point < pointCount; point++)
        {
            if (_mirroredPoints[point] < 0)
                continue;

            _mirroredPoints[point] = _points.Count;
            _points.Add(~point);
        }
    }

    private void WriteTopology()
    {
        _output.Resize(_points.Count, _primitives.Count, _vertices.Count);
        for (var index = 0; index < _points.Count; index++)
        {
            var isMirrored = _points[index] < 0;
            var point = isMirrored ? ~_points[index] : _points[index];
            var position = _source.Positions[point];
            if (IsOnPlane(point))
                position -= _settings.Normal * _heights[point];
            else if (isMirrored)
                position = MirrorPosition(position);

            _output.Positions[index] = position;
        }

        for (var index = 0; index < _vertices.Count; index++)
        {
            var point = _vertexPoints[index];
            _output.VertexPoints[index] = point >= 0 ? _originalPoints[point] : _mirroredPoints[~point];
        }

        for (var index = 0; index < _primitives.Count; index++)
        {
            var primitive = _primitives[index];
            _output.PrimitiveVertexOffsets[index] = _offsets[index];
            _output.PrimitiveKind[index] = _source.PrimitiveKind[primitive >= 0 ? primitive : ~primitive];
            _output.PrimitiveClosed[index] = _isClosed[index];
        }

        _output.PrimitiveVertexOffsets[_primitives.Count] = _vertices.Count;
        if (_output.Parts.Length != _parts.Count)
            _output.Parts = new PrimitivePart[_parts.Count];

        _parts.CopyTo(_output.Parts);
        _output.InvalidateTopologyCaches();
    }

    #region attributes
    private void WriteAttributes()
    {
        RemoveStaleAttributes();
        CarryAttributes(AttributeDomain.Point, _points);
        CarryAttributes(AttributeDomain.Vertex, _vertices);
        CarryAttributes(AttributeDomain.Primitive, _primitives);
        CarryAttributes(AttributeDomain.Part, _partSources);
        _edges.Carry(_source, _output, _points);
        SwapHandles();

        if (_settings.MirroredAttribute.Length == 0)
            return;

        if (_marks.Length != _primitives.Count)
            _marks = new float[_primitives.Count];

        for (var index = 0; index < _primitives.Count; index++)
            _marks[index] = _primitives[index] < 0 ? 1 : 0;

        // Marks from the last update would otherwise stay
        if (_output.Attributes.TryGet<float>(_settings.MirroredAttribute, AttributeDomain.Primitive, out var oldMarks) && !IsInSource(oldMarks))
        {
            oldMarks.Resize(_primitives.Count);
            Array.Clear(oldMarks.Values);
        }

        GeometryFaceMarks.Add(_output, _settings.MirroredAttribute, _marks);
    }

    /** Attributes that are still needed keep their buffers. */
    private void RemoveStaleAttributes()
    {
        var attributes = _output.Attributes;
        for (var index = attributes.Count - 1; index >= 0; index--)
        {
            var attribute = attributes[index];
            if (!IsInSource(attribute) && !IsMarks(attribute))
                attributes.Remove(attribute.Name, attribute.Domain);
        }
    }

    private bool IsMarks(GeometryAttribute attribute)
    {
        return attribute is GeometryAttribute<float> { Domain: AttributeDomain.Primitive }
               && string.Equals(attribute.Name, _settings.MirroredAttribute, StringComparison.OrdinalIgnoreCase);
    }

    private bool IsInSource(GeometryAttribute attribute)
    {
        for (var index = 0; index < _source.Attributes.Count; index++)
        {
            var candidate = _source.Attributes[index];
            if (candidate.Domain == attribute.Domain && candidate.ValueType == attribute.ValueType && candidate.TypeInfo == attribute.TypeInfo
                && string.Equals(candidate.Name, attribute.Name, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private void CarryAttributes(AttributeDomain domain, List<int> elements)
    {
        _copies.Clear();
        foreach (var element in elements)
            _copies.AddCopy(element >= 0 ? element : ~element);

        _copies.Apply(_source.Attributes, _output.Attributes, domain);
        for (var index = 0; index < _output.Attributes.Count; index++)
        {
            var attribute = _output.Attributes[index];
            if (attribute.Domain != domain)
                continue;

            if (attribute is GeometryAttribute<Vector3> vectors)
                MirrorVectors(vectors, elements);
            else if (attribute is GeometryAttribute<Vector4> { TypeInfo: AttributeTypeInfos.Quaternion } orientations)
                MirrorOrientations(orientations.Values, elements);
        }
    }

    private void MirrorVectors(GeometryAttribute<Vector3> attribute, List<int> elements)
    {
        if (attribute.TypeInfo is not (AttributeTypeInfos.Position or AttributeTypeInfos.Vector or AttributeTypeInfos.Normal))
            return;

        var isPosition = attribute.TypeInfo == AttributeTypeInfos.Position;
        var values = attribute.Values;
        for (var index = 0; index < elements.Count; index++)
        {
            if (elements[index] < 0)
                values[index] = isPosition ? MirrorPosition(values[index]) : MirrorVector(values[index]);
        }
    }

    /// <summary>
    /// A rotation can't mirror all three axes. Y and Z are mirrored and X is reversed, so that copies placed along a
    /// surface normal (Z) still point outwards, and X follows the reversed direction of curves.
    /// </summary>
    private void MirrorOrientations(Vector4[] values, List<int> elements)
    {
        var halfTurn = new Quaternion(_settings.Normal, 0);
        var halfTurnAroundX = new Quaternion(1, 0, 0, 0);
        for (var index = 0; index < elements.Count; index++)
        {
            if (elements[index] >= 0)
                continue;

            var value = values[index];
            var mirrored = halfTurn * new Quaternion(value.X, value.Y, value.Z, value.W) * halfTurnAroundX;
            values[index] = new Vector4(mirrored.X, mirrored.Y, mirrored.Z, mirrored.W);
        }
    }

    /** Mirrored curves run backwards, and where a curve continues in its copy, the handles become symmetrical. */
    private void SwapHandles()
    {
        if (_handlesIn == null || _handlesOut == null
            || !_output.Attributes.TryGet<Vector3>(GeometryAttributeNames.HandleIn, AttributeDomain.Point, out var handlesIn)
            || !_output.Attributes.TryGet<Vector3>(GeometryAttributeNames.HandleOut, AttributeDomain.Point, out var handlesOut))
            return;

        for (var index = 0; index < _points.Count; index++)
        {
            if (_points[index] < 0)
                (handlesIn.Values[index], handlesOut.Values[index]) = (handlesOut.Values[index], handlesIn.Values[index]);
        }

        foreach (var (point, isStart) in _seamEnds)
        {
            var index = _originalPoints[point];
            if (isStart)
                handlesIn.Values[index] = MirrorVector(handlesOut.Values[index]);
            else
                handlesOut.Values[index] = MirrorVector(handlesIn.Values[index]);
        }
    }
    #endregion

    private Vector3 MirrorPosition(Vector3 position) => position - _settings.Normal * (2 * Vector3.Dot(position - _settings.Center, _settings.Normal));

    private Vector3 MirrorVector(Vector3 vector) => vector - _settings.Normal * (2 * Vector3.Dot(vector, _settings.Normal));

    private Geometry _source = null!;
    private Settings _settings;
    private Vector3[]? _handlesIn;
    private Vector3[]? _handlesOut;

    /** Per source point: the signed distance from the plane. */
    private float[] _heights = [];
    private bool[] _isUsed = [];
    private bool[] _isOnCurve = [];

    /** Per source point: the index of the point and of its copy in the output, or -1. */
    private int[] _originalPoints = [];
    private int[] _mirroredPoints = [];

    private readonly List<int> _points = [];
    private readonly List<int> _vertices = [];
    private readonly List<int> _primitives = [];
    private readonly List<int> _partSources = [];

    /** Per output vertex: its source point, or ~point for the copy. */
    private readonly List<int> _vertexPoints = [];
    private readonly List<int> _offsets = [];
    private readonly List<bool> _isClosed = [];
    private readonly List<bool> _hasPart = [];
    private readonly List<PrimitivePart> _parts = [];

    /** Source points where a curve continues in its copy, at the curve's start or end. */
    private readonly List<(int Point, bool IsStart)> _seamEnds = [];

    private readonly GeometryAttributeBlend _copies = new();
    private readonly GeometryEdgeCarrier _edges = new();
    private readonly Geometry _output = new();
    private float[] _marks = [];
}
