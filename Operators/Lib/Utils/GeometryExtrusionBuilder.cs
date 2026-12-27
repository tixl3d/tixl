#nullable enable
using System;
using System.Collections.Generic;
using T3.Core.DataTypes;
using T3.Core.Utils;

namespace Lib.Utils;

/// <summary>
/// Extrudes groups of polygons for [ExtrudeFaces]. The caps copy the faces of a group, and quad walls follow the edges
/// that only one of its faces uses, so holes and borders of any shape work and a closed group gets no walls. Points
/// move along the normals of the group's faces around them, far enough that the faces keep their distance: a flat group
/// moves as one, and a bent one grows like a shell. Point, vertex and primitive attributes are copied from the source.
/// </summary>
internal sealed class GeometryExtrusionBuilder
{
    /// <param name="EndScale">Size of the cross-section at the end.</param>
    /// <param name="Inset">Distance that the border moves in until the end, before it is scaled.</param>
    /// <param name="Profile">Shape of the sides, from 0 at the source faces to 1 at the end: at a value of 1 the outline is
    /// unchanged, at 0 the scale and inset apply fully. A straight line if empty.</param>
    /// <param name="Twist">Rotation of the end around the group's normal, in radians.</param>
    public readonly record struct Options(int Segments, Vector2 Distribution, float EndScale, float Inset, Curve? Profile, float Twist,
                                          bool StartCap, bool EndCap, bool Sides);

    public Geometry Output => _output;
    public int PrimitiveCount => _faceOffsets.Count - 1;

    /// <summary>After <see cref="Begin"/>: whether the profile leaves the outline unchanged everywhere, so scale and inset do nothing.</summary>
    public bool IsProfileFlat { get; private set; }

    public void Begin(Geometry source, Options options)
    {
        _source = source;
        _edges = source.Edges;
        _options = options;
        _positions.Clear();
        _pointSources.Clear();
        _pointHeights.Clear();
        _corners.Clear();
        _cornerSources.Clear();
        _normals.Clear();
        _faceOffsets.Clear();
        _faceOffsets.Add(0);
        _faceSources.Clear();
        _faceRoles.Clear();
        _parts.Clear();
        _partAttributes.Clear();
        _bridgeEdges.Clear();
        _sharedSourcePoints.Clear();

        if (_localPoints.Length < source.PointCount)
            _localPoints = new int[source.PointCount];

        Array.Fill(_localPoints, -1, 0, source.PointCount);
        CollectRingHeights();
    }

    /// <summary>Closes a part; without a start cap, only extrusions of the same part share their source points.</summary>
    public void AddPart(PrimitivePart part, int sourcePartIndex)
    {
        _parts.Add(part);
        _partAttributes.AddCopy(sourcePartIndex);
        _sharedSourcePoints.Clear();
    }

    /// <summary>
    /// Copies faces without extruding them, with their normals. They share points with each other and, without a source
    /// cap, with the extrusions of the same part.
    /// </summary>
    public void AddUnchangedFaces(List<int> faces, Vector3[] faceNormals)
    {
        if (faces.Count == 0)
            return;

        _depth = 0;
        _isUnchanged = true;
        CollectGroup(faces, faceNormals);
        ClearRings();
        var firstCorner = _corners.Count;
        AddCap(faces, faceNormals, ring: 0, reverse: false, FaceRoles.Unchanged);

        if (_source.Attributes.TryGet<Vector3>(GeometryAttributeNames.Normal, AttributeDomain.Vertex, out var normals))
        {
            for (var corner = firstCorner; corner < _corners.Count; corner++)
                _normals[corner] = normals.Values[_cornerSources[corner]];
        }

        EndGroup();
        _isUnchanged = false;
    }

    /// <param name="faceNormals">Normalized normals of all source primitives.</param>
    /// <param name="depth">A negative depth pushes the faces in.</param>
    public void AddGroup(List<int> faces, Vector3[] faceNormals, float depth)
    {
        _depth = depth;
        CollectGroup(faces, faceNormals);
        ClearRings();
        CollectInset(faces);

        // Pushed in, a closed solid lies behind its faces
        var isInverted = _options.StartCap && _depth < 0;
        if (_options.StartCap)
            AddCap(faces, faceNormals, ring: 0, reverse: !isInverted, FaceRoles.StartCap);

        if (_options.EndCap)
            AddCap(faces, faceNormals, _ringHeights.Count - 1, reverse: isInverted, FaceRoles.EndCap);

        if (_options.Sides)
            AddWalls(faces, faceNormals, isInverted);

        EndGroup();
    }

    /// <summary>Positions of all rings with the border moved in, if there is an inset and the group has a border.</summary>
    private void CollectInset(List<int> faces)
    {
        if (_options.Inset == 0)
            return;

        _groupPositions.Clear();
        foreach (var point in _groupPoints)
            _groupPositions.Add(_source.Positions[point]);

        _borderEdges.Clear();
        foreach (var face in faces)
        {
            var start = _source.PrimitiveVertexOffsets[face];
            var end = _source.PrimitiveVertexOffsets[face + 1];
            for (var corner = start; corner < end; corner++)
            {
                if (_edgeUses[_edges.CornerEdgeIndices[corner]] == 1)
                    _borderEdges.Add((_localPoints[_source.VertexPoints[corner]], _localPoints[_source.VertexPoints[corner + 1 == end ? start : corner + 1]]));
            }
        }

        _hasInset = _borderInset.TryCompute(_groupPositions, _borderEdges, _center, _axis, _ringInsets, _insetPositions, _insetMergedPoints);
    }

    private void ClearRings()
    {
        _hasInset = false;
        _ringPoints.Clear();
        for (var index = 0; index < _groupPoints.Count * _ringHeights.Count; index++)
            _ringPoints.Add(-1);

        _collapsedPoints.Clear();
        for (var ring = 0; ring < _ringHeights.Count; ring++)
            _collapsedPoints.Add(-1);
    }

    private void EndGroup()
    {
        foreach (var point in _groupPoints)
            _localPoints[point] = -1;
    }

    /// <param name="heightAttribute">Name for a point attribute with the position along the extrusion, or empty.</param>
    /// <param name="capAttribute">Name for a primitive attribute that is 1 on the end caps, or empty.</param>
    /// <param name="sideAttribute">Name for a primitive attribute that is 1 on the walls, or empty. May be the same.</param>
    public void Finish(string heightAttribute, string capAttribute, string sideAttribute)
    {
        var pointCount = _positions.Count;
        var primitiveCount = PrimitiveCount;
        var vertexCount = _corners.Count;
        _output.Resize(pointCount, primitiveCount, vertexCount);
        _positions.CopyTo(_output.Positions);
        _corners.CopyTo(_output.VertexPoints);
        _faceOffsets.CopyTo(_output.PrimitiveVertexOffsets);
        _output.SetAllPrimitiveKinds(PrimitiveKinds.Polygon);
        _output.Parts = _parts.ToArray();
        _output.Attributes.Clear();
        CarryAttributes(heightAttribute, capAttribute, sideAttribute);

        var normals = _output.Attributes.GetOrCreate<Vector3>(GeometryAttributeNames.Normal, AttributeDomain.Vertex, vertexCount);
        _normals.CopyTo(normals.Values);
        MarkFaces(capAttribute, FaceRoles.EndCap);
        MarkFaces(sideAttribute, FaceRoles.Side);
        if (heightAttribute.Length > 0)
            _pointHeights.CopyTo(_output.Attributes.GetOrCreate<float>(heightAttribute, AttributeDomain.Point, pointCount).Values);

        _output.InvalidateTopologyCaches();
        WriteBridgeEdges();
    }

    /// <summary>Unchanged faces keep their marks from earlier ops, except for the Selection, which starts over.</summary>
    private void MarkFaces(string attributeName, FaceRoles role)
    {
        if (attributeName.Length == 0)
            return;

        var primitiveCount = PrimitiveCount;
        if (!_output.Attributes.TryGet<float>(attributeName, AttributeDomain.Primitive, out var attribute))
        {
            attribute = _output.Attributes.GetOrCreate<float>(attributeName, AttributeDomain.Primitive, primitiveCount);
            Array.Clear(attribute.Values, 0, primitiveCount);
            if (!GeometryAttributeChoices.WritesSelection(attributeName))
                CopyMarksOfUnchangedFaces(attributeName, attribute.Values);
        }

        for (var face = 0; face < primitiveCount; face++)
        {
            if (_faceRoles[face] == role)
                attribute.Values[face] = 1;
        }
    }

    private void CopyMarksOfUnchangedFaces(string attributeName, float[] marks)
    {
        if (_sourceWeights.Length < _source.PrimitiveCount)
            _sourceWeights = new float[_source.PrimitiveCount];

        if (_sourcePointWeights.Length < _source.PointCount)
            _sourcePointWeights = new float[_source.PointCount];

        if (!GeometryElements.TryGetWeights(_source, AttributeDomain.Primitive, attributeName, _sourceWeights, _sourcePointWeights))
            return;

        for (var face = 0; face < PrimitiveCount; face++)
        {
            if (_faceRoles[face] == FaceRoles.Unchanged)
                marks[face] = _sourceWeights[_faceSources[face]];
        }
    }

    /// <summary>Heights of the point rings from 0 at the source to 1 at the end.</summary>
    private void CollectRingHeights()
    {
        _ringHeights.Clear();
        _ringHeights.Add(0);
        for (var ring = 1; ring < _options.Segments; ring++)
        {
            // Rings that fall together would only add faces without an area
            var height = MathUtils.ApplyGainAndBias(ring / (float)_options.Segments, _options.Distribution.X, _options.Distribution.Y);
            if (height - _ringHeights[^1] > MinRingDistance && 1 - height > MinRingDistance)
                _ringHeights.Add(height);
        }

        _ringHeights.Add(1);
        _ringScales.Clear();
        _ringInsets.Clear();
        IsProfileFlat = true;
        var profile = _options.Profile;
        foreach (var height in _ringHeights)
        {
            var amount = profile != null && profile.Table.Count > 0 ? 1 - (float)profile.GetSampledValue(height) : height;
            IsProfileFlat &= MathF.Abs(amount) < 1e-4f;
            _ringScales.Add(MathF.Max(MathUtils.Lerp(1, _options.EndScale, amount), 0));
            _ringInsets.Add(_options.Inset * amount);
        }
    }

    /// <summary>Points, edge uses, center and directions of a group.</summary>
    private void CollectGroup(List<int> faces, Vector3[] faceNormals)
    {
        _groupPoints.Clear();
        _directions.Clear();
        _angleSums.Clear();
        _edgeUses.Clear();
        var positions = _source.Positions;
        var vertexPoints = _source.VertexPoints;
        var offsets = _source.PrimitiveVertexOffsets;
        var centerSum = Vector3.Zero;
        var areaSum = 0f;
        var normalSum = Vector3.Zero;

        foreach (var face in faces)
        {
            var start = offsets[face];
            var end = offsets[face + 1];
            var normal = faceNormals[face];
            var origin = positions[vertexPoints[start]];
            for (var corner = start; corner < end; corner++)
            {
                var point = vertexPoints[corner];
                var position = positions[point];
                var next = positions[vertexPoints[corner + 1 == end ? start : corner + 1]];
                var previous = positions[vertexPoints[corner == start ? end - 1 : corner - 1]];
                var local = _localPoints[point];
                if (local < 0)
                {
                    local = _groupPoints.Count;
                    _localPoints[point] = local;
                    _groupPoints.Add(point);
                    _directions.Add(Vector3.Zero);
                    _angleSums.Add(0);
                }

                // Weighted by angle, so it doesn't matter into how many faces a flat side is split
                var angle = GetAngle(previous - position, next - position) + MinAngle;
                _directions[local] += normal * angle;
                _angleSums[local] += angle;

                var area = Vector3.Dot(Vector3.Cross(position - origin, next - origin), normal);
                centerSum += (origin + position + next) / 3 * area;
                areaSum += area;
                normalSum += normal * area;

                var edge = _edges.CornerEdgeIndices[corner];
                _edgeUses[edge] = _edgeUses.GetValueOrDefault(edge) + 1;
            }
        }

        _center = areaSum > 0 ? centerSum / areaSum : positions[_groupPoints[0]];

        // The normals of a closed group cancel out, so it has no axis to twist around
        _axis = normalSum.Length() > areaSum * 1e-3f ? Vector3.Normalize(normalSum) : Vector3.Zero;
        if (faces.Count == 1)
            _axis = faceNormals[faces[0]];

        for (var local = 0; local < _directions.Count; local++)
        {
            if (faces.Count == 1)
            {
                _directions[local] = _axis;
                continue;
            }

            // Points at an edge have to move further for the faces to keep their distance
            var average = _directions[local] / _angleSums[local];
            var length = average.Length();
            _directions[local] = length > 1e-4f ? average / length / MathF.Max(length, MinMiter) : _axis;
        }
    }

    private static float GetAngle(Vector3 a, Vector3 b)
    {
        return MathF.Atan2(Vector3.Cross(a, b).Length(), Vector3.Dot(a, b));
    }

    private void AddCap(List<int> faces, Vector3[] faceNormals, int ring, bool reverse, FaceRoles role)
    {
        var vertexPoints = _source.VertexPoints;
        foreach (var face in faces)
        {
            var start = _source.PrimitiveVertexOffsets[face];
            var end = _source.PrimitiveVertexOffsets[face + 1];
            BeginFace();
            for (var step = 0; step < end - start; step++)
            {
                var corner = reverse ? end - 1 - step : start + step;
                AddFaceCorner(GetRingPoint(ring, _localPoints[vertexPoints[corner]]), corner);
            }

            if (!TryEndFace(face, reverse ? -faceNormals[face] : faceNormals[face], role))
                continue;

            for (var corner = start; corner < end; corner++)
            {
                if (!IsSlit(_edges.CornerEdgeIndices[corner]))
                    continue;

                var a = GetRingPoint(ring, _localPoints[vertexPoints[corner]]);
                var b = GetRingPoint(ring, _localPoints[vertexPoints[corner + 1 == end ? start : corner + 1]]);
                _bridgeEdges.Add((Math.Min(a, b), Math.Max(a, b)));
            }
        }
    }

    /// <summary>Whether a single face uses an edge twice, which connects a hole to its outline.</summary>
    private bool IsSlit(int edge) => _edges.Edges[edge].Face1 < 0 && _edgeUses[edge] > 1;

    private void AddWalls(List<int> faces, Vector3[] faceNormals, bool isInverted)
    {
        var vertexPoints = _source.VertexPoints;
        foreach (var face in faces)
        {
            var start = _source.PrimitiveVertexOffsets[face];
            var end = _source.PrimitiveVertexOffsets[face + 1];
            for (var corner = start; corner < end; corner++)
            {
                if (_edgeUses[_edges.CornerEdgeIndices[corner]] != 1)
                    continue;

                var nextCorner = corner + 1 == end ? start : corner + 1;
                var from = _localPoints[vertexPoints[corner]];
                var to = _localPoints[vertexPoints[nextCorner]];

                // Walls without a height face where they would with one
                var outward = Vector3.Cross(_source.Positions[vertexPoints[nextCorner]] - _source.Positions[vertexPoints[corner]], faceNormals[face]);
                var fallbackNormal = outward.LengthSquared() > 1e-24f ? Vector3.Normalize(outward) : faceNormals[face];
                if (_depth < 0 && !isInverted)
                    fallbackNormal = -fallbackNormal;

                for (var ring = 0; ring < _ringHeights.Count - 1; ring++)
                {
                    // The face lies on the left of its edges and the rings rise along its normal, so this faces outwards
                    var lowerRing = isInverted ? ring + 1 : ring;
                    var upperRing = isInverted ? ring : ring + 1;
                    BeginFace();
                    AddFaceCorner(GetRingPoint(lowerRing, from), corner);
                    AddFaceCorner(GetRingPoint(lowerRing, to), nextCorner);
                    AddFaceCorner(GetRingPoint(upperRing, to), nextCorner);
                    AddFaceCorner(GetRingPoint(upperRing, from), corner);
                    TryEndFace(face, fallbackNormal, FaceRoles.Side);
                }
            }
        }
    }

    /// <summary>Output point of a group point on a ring; points are only created when a face uses them.</summary>
    private int GetRingPoint(int ring, int local)
    {
        var slot = ring * _groupPoints.Count + local;
        if (_ringPoints[slot] >= 0)
            return _ringPoints[slot];

        // Corners meet where a short side has shrunk to nothing
        if (_hasInset && _insetMergedPoints[slot] != local)
            return _ringPoints[slot] = GetRingPoint(ring, _insetMergedPoints[slot]);

        var scale = _isUnchanged ? 1 : _ringScales[ring];
        var isCollapsed = scale <= 0;
        int point;
        if (isCollapsed && _collapsedPoints[ring] >= 0)
        {
            point = _collapsedPoints[ring];
        }
        else
        {
            var position = GetPosition(ring, local, scale);
            var sharesPoints = ring == 0 && !_options.StartCap;
            if (!sharesPoints || !_sharedSourcePoints.TryGetValue(position, out point))
            {
                point = _positions.Count;
                _positions.Add(position);
                _pointSources.Add(_groupPoints[local]);
                _pointHeights.Add(_ringHeights[ring]);
                if (sharesPoints)
                    _sharedSourcePoints[position] = point;
            }

            if (isCollapsed)
                _collapsedPoints[ring] = point;
        }

        _ringPoints[slot] = point;
        return point;
    }

    /// <param name="scale">Scale around the center, after the border was moved.</param>
    private Vector3 GetPosition(int ring, int local, float scale)
    {
        var position = _source.Positions[_groupPoints[local]];
        var direction = _directions[local];
        var height = _ringHeights[ring];

        // Unchanged points keep their exact position, so neighboring extrusions can share them
        var size = scale;
        if (_hasInset)
        {
            position = _insetPositions[ring * _groupPoints.Count + local];
            size *= _borderInset.Sizes[ring];
        }

        if (scale != 1)
            position = _center + (position - _center) * scale;

        if (size != 1)
            direction = Vector3.Lerp(_axis, direction, MathF.Min(size, 1));

        if (_options.Twist != 0 && height > 0 && _axis != Vector3.Zero)
        {
            var rotation = Quaternion.CreateFromAxisAngle(_axis, _options.Twist * height);
            position = _center + Vector3.Transform(position - _center, rotation);
            direction = Vector3.Transform(direction, rotation);
        }

        return position + direction * (_depth * height);
    }

    private void BeginFace() => _faceStart = _corners.Count;

    /** Repeated points, e.g. where a ring collapses, are left out. */
    private void AddFaceCorner(int point, int sourceCorner)
    {
        if (_corners.Count > _faceStart && _corners[^1] == point)
            return;

        _corners.Add(point);
        _cornerSources.Add(sourceCorner);
    }

    private bool TryEndFace(int sourceFace, Vector3 fallbackNormal, FaceRoles role)
    {
        while (_corners.Count - _faceStart > 1 && _corners[^1] == _corners[_faceStart])
        {
            _corners.RemoveAt(_corners.Count - 1);
            _cornerSources.RemoveAt(_cornerSources.Count - 1);
        }

        var count = _corners.Count - _faceStart;
        if (count < 3)
        {
            _corners.RemoveRange(_faceStart, count);
            _cornerSources.RemoveRange(_faceStart, count);
            return false;
        }

        // Relative to the first corner, to stay precise far away from the origin
        var origin = _positions[_corners[_faceStart]];
        var normal = Vector3.Zero;
        for (var index = _faceStart + 1; index < _corners.Count - 1; index++)
            normal += Vector3.Cross(_positions[_corners[index]] - origin, _positions[_corners[index + 1]] - origin);

        normal = normal.LengthSquared() > 1e-24f ? Vector3.Normalize(normal) : fallbackNormal;
        for (var index = 0; index < count; index++)
            _normals.Add(normal);

        _faceOffsets.Add(_corners.Count);
        _faceSources.Add(sourceFace);
        _faceRoles.Add(role);
        return true;
    }

    private void CarryAttributes(string heightAttribute, string capAttribute, string sideAttribute)
    {
        _pointStencil.Clear();
        foreach (var point in _pointSources)
            _pointStencil.AddCopy(point);

        _vertexStencil.Clear();
        foreach (var corner in _cornerSources)
            _vertexStencil.AddCopy(corner);

        _primitiveStencil.Clear();
        foreach (var face in _faceSources)
            _primitiveStencil.AddCopy(face);

        _writtenAttributes.Clear();
        _writtenAttributes.Add(GeometryAttributeNames.HandleIn);
        _writtenAttributes.Add(GeometryAttributeNames.HandleOut);
        _writtenAttributes.Add(GeometryAttributeNames.Normal);
        if (capAttribute.Length > 0)
            _writtenAttributes.Add(capAttribute);

        if (sideAttribute.Length > 0)
            _writtenAttributes.Add(sideAttribute);

        if (heightAttribute.Length > 0)
            _writtenAttributes.Add(heightAttribute);

        _pointStencil.Apply(_source.Attributes, _output.Attributes, AttributeDomain.Point, _writtenAttributes);
        _vertexStencil.Apply(_source.Attributes, _output.Attributes, AttributeDomain.Vertex, _writtenAttributes);
        _primitiveStencil.Apply(_source.Attributes, _output.Attributes, AttributeDomain.Primitive, _writtenAttributes);
        _partAttributes.Apply(_source.Attributes, _output.Attributes, AttributeDomain.Part, _writtenAttributes);
    }

    /// <summary>Marks the slits in the caps, so other ops can tell them from the outline.</summary>
    private void WriteBridgeEdges()
    {
        if (_bridgeEdges.Count == 0)
            return;

        var edges = _output.Edges.Edges;
        var isBridge = _output.Attributes.GetOrCreate<float>(GeometryAttributeNames.IsBridge, AttributeDomain.Edge, edges.Length).Values;
        for (var index = 0; index < edges.Length; index++)
        {
            var edge = edges[index];
            isBridge[index] = _bridgeEdges.Contains((Math.Min(edge.PointA, edge.PointB), Math.Max(edge.PointA, edge.PointB))) ? 1 : 0;
        }
    }

    private enum FaceRoles
    {
        Unchanged,
        StartCap,
        EndCap,
        Side,
    }

    private const float MinRingDistance = 1e-5f;
    private const float MinAngle = 1e-4f;

    /** Limits how far points at sharp edges move to four times the depth. */
    private const float MinMiter = 0.25f;

    private Geometry _source = null!;
    private EdgeTopology _edges = null!;
    private Options _options;

    /** The current group. */
    private float _depth;
    private bool _isUnchanged;
    private Vector3 _center;
    private Vector3 _axis;
    private readonly List<int> _groupPoints = [];
    private readonly List<Vector3> _directions = [];
    private readonly List<float> _angleSums = [];
    private readonly Dictionary<int, int> _edgeUses = [];
    private readonly List<int> _ringPoints = [];
    private readonly List<int> _collapsedPoints = [];
    private readonly GeometryBorderInset _borderInset = new();
    private readonly List<Vector3> _groupPositions = [];
    private readonly List<(int From, int To)> _borderEdges = [];
    private bool _hasInset;

    /** Per ring and group point. */
    private readonly List<Vector3> _insetPositions = [];

    private readonly List<int> _insetMergedPoints = [];
    private int _faceStart;

    /** Per source point: its index in the current group, or -1. */
    private int[] _localPoints = [];

    private readonly List<float> _ringHeights = [];
    private readonly List<float> _ringScales = [];
    private readonly List<float> _ringInsets = [];
    private readonly Dictionary<Vector3, int> _sharedSourcePoints = [];

    private readonly List<Vector3> _positions = [];
    private readonly List<int> _pointSources = [];
    private readonly List<float> _pointHeights = [];
    private readonly List<int> _corners = [];
    private readonly List<int> _cornerSources = [];
    private readonly List<Vector3> _normals = [];
    private readonly List<int> _faceOffsets = [0];
    private readonly List<int> _faceSources = [];

    private readonly List<FaceRoles> _faceRoles = [];
    private float[] _sourceWeights = [];
    private float[] _sourcePointWeights = [];

    private readonly List<PrimitivePart> _parts = [];
    private readonly HashSet<(int A, int B)> _bridgeEdges = [];
    private readonly GeometryAttributeStencil _pointStencil = new();
    private readonly GeometryAttributeStencil _vertexStencil = new();
    private readonly GeometryAttributeStencil _primitiveStencil = new();
    private readonly GeometryAttributeStencil _partAttributes = new();
    private readonly List<string> _writtenAttributes = [];
    private readonly Geometry _output = new();
}
