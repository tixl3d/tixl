#nullable enable
using System;
using System.Collections.Generic;
using System.Numerics;
using T3.Core.DataTypes;

namespace Lib.Utils;

/// <summary>
/// Builds the surface that a <see cref="SweptProfile"/> leaves behind when it moves through a row of rings, as
/// [SweepCurves] and [RevolveCurves] use it: walls between the rings and caps at both ends, which share their points, so
/// closed profiles become closed solids. Reuse one per op; it keeps its buffers.
/// </summary>
internal sealed class ProfileSweeper
{
    /// <summary>Where the profile is at one step: its origin, and what its X and Y axis become.</summary>
    /// <param name="Progress">Position along the way in 0..1, for texture coordinates.</param>
    /// <param name="IsCollapsed">The profile has no size here, so all its points become one.</param>
    public readonly record struct Ring(Vector3 Origin, Vector3 AxisX, Vector3 AxisY, float Progress, bool IsCollapsed = false)
    {
        public Vector3 Place(Vector2 position) => Origin + AxisX * position.X + AxisY * position.Y;
    }

    /// <summary>What the rings are for.</summary>
    /// <param name="MovesForward">The profile moves towards its +Z side. Otherwise the surface is turned inside out to face outwards again.</param>
    /// <param name="MergesOnAxis">Points of the profile on the line through AxisCenter, across AxisNormal, don't move and are shared by all rings.</param>
    public readonly record struct Settings(bool HasCaps, bool FlatShading, float SmoothAngleDeg, bool MovesForward = true,
                                           bool MergesOnAxis = false, Vector2 AxisCenter = default, Vector2 AxisNormal = default, float AxisTolerance = 0);

    /// <summary>The rings of all sweeps that follow. Rings before or after the used range only help to shade its ends.</summary>
    public List<Ring> Rings { get; } = [];

    /// <summary>The last ring is followed by the first one.</summary>
    public bool IsRingLoop { get; set; }

    /// <summary>Set if a surface was left out because of its size.</summary>
    public bool ExceededLimit { get; private set; }

    public void Begin(SweptProfile profile)
    {
        _profile = profile;
        ExceededLimit = false;
        _positions.Clear();
        _pointSources.Clear();
        _corners.Clear();
        _vertexSources.Clear();
        _normals.Clear();
        _texCoords.Clear();
        _offsets.Clear();
        _offsets.Add(0);
        _faceSources.Clear();
        _isSide.Clear();
        _isStartCap.Clear();
        _isEndCap.Clear();
        _parts.Clear();
        _partSources.Clear();
        if (_localIndices.Length < profile.Geometry.PointCount)
            _localIndices = new int[profile.Geometry.PointCount];
    }

    /// <summary>Moves one section of the profile from a ring over a number of steps and adds the result as one part.</summary>
    public void AddPart(SweptProfile.Section section, int firstRing, int stepCount, in Settings settings, Vector3 pivot, int id, int seed)
    {
        _settings = settings;
        _smoothCos = settings.FlatShading ? 2 : MathF.Cos(settings.SmoothAngleDeg * MathF.PI / 180);
        _firstRing = firstRing;
        _stepCount = stepCount;
        _isClosed = IsRingLoop && stepCount == Rings.Count;
        var ringCount = _isClosed ? stepCount : stepCount + 1;
        if (_positions.Count + (long)ringCount * section.PointCount > MaxPointCount)
        {
            ExceededLimit = true;
            return;
        }

        var faceStart = _offsets.Count - 1;
        AddPoints(section, ringCount);
        AddWalls(section);
        if (settings.HasCaps && !_isClosed && section.FaceCount > 0)
        {
            AddCap(section, isStart: true);
            AddCap(section, isStart: false);
        }

        var faceCount = _offsets.Count - 1 - faceStart;
        if (faceCount == 0)
            return;

        _parts.Add(new PrimitivePart(faceStart, faceCount, pivot, id, seed));
        _partSources.Add(section.SourcePart);
    }

    /// <param name="profileSource">The geometry the profile was loaded from; its part attributes are passed on.</param>
    /// <param name="sideAttribute">Name of the primitive attribute that marks the walls, or empty. Names may be the same.</param>
    public void Finish(Geometry target, Geometry profileSource, string sideAttribute, string startCapAttribute, string endCapAttribute)
    {
        // A Selection without any selected face would silently disable the ops that follow
        startCapAttribute = GeometryAttributeChoices.WritesSelection(startCapAttribute) && !_isStartCap.Contains(1) ? string.Empty : startCapAttribute;
        endCapAttribute = GeometryAttributeChoices.WritesSelection(endCapAttribute) && !_isEndCap.Contains(1) ? string.Empty : endCapAttribute;

        RemoveUnusedPoints();
        var vertexCount = _corners.Count;
        target.Resize(_positions.Count, _offsets.Count - 1, vertexCount);
        _positions.CopyTo(target.Positions);
        _corners.CopyTo(target.VertexPoints);
        _offsets.CopyTo(target.PrimitiveVertexOffsets);
        target.SetAllPrimitiveKinds(PrimitiveKinds.Polygon);
        if (target.Parts.Length != _parts.Count)
            target.Parts = new PrimitivePart[_parts.Count];

        _parts.CopyTo(target.Parts);
        target.InvalidateTopologyCaches();

        _marks[0] = sideAttribute;
        _marks[1] = startCapAttribute;
        _marks[2] = endCapAttribute;
        RemoveStaleAttributes(target.Attributes, profileSource.Attributes);
        CarryAttributes(target, profileSource);
        GeometryFaceMarks.Add(target, sideAttribute, CollectionsMarshal.AsSpan(_isSide));
        GeometryFaceMarks.Add(target, startCapAttribute, CollectionsMarshal.AsSpan(_isStartCap));
        GeometryFaceMarks.Add(target, endCapAttribute, CollectionsMarshal.AsSpan(_isEndCap));
    }

    private void AddPoints(in SweptProfile.Section section, int ringCount)
    {
        var positions = _profile.Geometry.Positions;
        var idCount = ringCount * section.PointCount;
        if (_pointIds.Length < idCount)
            _pointIds = new int[Math.Max(idCount, _pointIds.Length * 2)];

        _pointsPerRing = section.PointCount;
        for (var index = 0; index < section.PointCount; index++)
            _localIndices[_profile.OutlinePoints[section.PointStart + index]] = index;

        for (var step = 0; step < ringCount; step++)
        {
            var ring = GetRing(step);
            for (var index = 0; index < section.PointCount; index++)
            {
                var source = _profile.OutlinePoints[section.PointStart + index];
                var position = ToSection(positions[source]);
                var id = step * _pointsPerRing + index;
                if (ring.IsCollapsed && index > 0)
                {
                    _pointIds[id] = _pointIds[step * _pointsPerRing];
                }
                else if (step > 0 && IsOnAxis(position))
                {
                    _pointIds[id] = _pointIds[index];
                }
                else
                {
                    _pointIds[id] = _positions.Count;
                    _positions.Add(ring.Place(position));
                    _pointSources.Add(source);
                }
            }
        }
    }

    private bool IsOnAxis(Vector2 position)
    {
        return _settings.MergesOnAxis && MathF.Abs(Vector2.Dot(position - _settings.AxisCenter, _settings.AxisNormal)) <= _settings.AxisTolerance;
    }

    private void AddWalls(in SweptProfile.Section section)
    {
        var positions = _profile.Geometry.Positions;
        for (var step = 0; step < _stepCount; step++)
        {
            var nextStep = _isClosed && step == _stepCount - 1 ? 0 : step + 1;
            var progress = GetRing(step).Progress;
            var nextProgress = GetRing(step + 1).Progress;
            if (nextProgress <= progress && IsRingLoop)
                nextProgress += 1;

            for (var index = section.EdgeStart; index < section.EdgeStart + section.EdgeCount; index++)
            {
                var edge = _profile.Edges[index];
                var localA = _localIndices[edge.PointA];
                var localB = _localIndices[edge.PointB];
                var a = ToSection(positions[edge.PointA]);
                var b = ToSection(positions[edge.PointB]);

                _face.Clear();
                AddFaceCorner(new Corner(GetPointId(step, localA), edge.VertexA, a, b, edge.NormalA, 0, new Vector2(edge.UA, progress)));
                AddFaceCorner(new Corner(GetPointId(step, localB), edge.VertexB, b, a, edge.NormalB, 0, new Vector2(edge.UB, progress)));
                AddFaceCorner(new Corner(GetPointId(nextStep, localB), edge.VertexB, b, a, edge.NormalB, 1, new Vector2(edge.UB, nextProgress)));
                AddFaceCorner(new Corner(GetPointId(nextStep, localA), edge.VertexA, a, b, edge.NormalA, 1, new Vector2(edge.UA, nextProgress)));
                if (_face.Count > 1 && _face[^1].Point == _face[0].Point)
                    _face.RemoveAt(_face.Count - 1);

                if (_face.Count >= 3)
                    WriteWall(step, edge.Primitive);
            }
        }
    }

    /** Where points are merged, a quad becomes a triangle, or disappears. */
    private void AddFaceCorner(in Corner corner)
    {
        if (_face.Count == 0 || _face[^1].Point != corner.Point)
            _face.Add(corner);
    }

    private void WriteWall(int step, int source)
    {
        var flatNormal = GetFaceNormal();
        for (var index = 0; index < _face.Count; index++)
        {
            var corner = _face[_settings.MovesForward ? index : _face.Count - 1 - index];
            _corners.Add(corner.Point);
            _vertexSources.Add(corner.Vertex);
            _texCoords.Add(corner.TexCoord);
            _normals.Add(_settings.FlatShading ? flatNormal : GetSmoothNormal(step, corner, flatNormal));
        }

        EndFace(source, isSide: 1, isStartCap: 0, isEndCap: 0);
    }

    private void EndFace(int source, float isSide, float isStartCap, float isEndCap)
    {
        _offsets.Add(_corners.Count);
        _faceSources.Add(source);
        _isSide.Add(isSide);
        _isStartCap.Add(isStartCap);
        _isEndCap.Add(isEndCap);
    }

    private Vector3 GetFaceNormal()
    {
        var sum = Vector3.Zero;
        var origin = _positions[_face[0].Point];
        for (var index = 1; index < _face.Count - 1; index++)
            sum += Vector3.Cross(_positions[_face[index].Point] - origin, _positions[_face[index + 1].Point] - origin);

        return Normalize(_settings.MovesForward ? sum : -sum, Vector3.UnitY);
    }

    /** Averages the normals before and after the ring unless they form a sharp edge. */
    private Vector3 GetSmoothNormal(int step, in Corner corner, Vector3 flatNormal)
    {
        var own = GetWallNormal(step, corner, flatNormal);
        var neighborStep = corner.RingOffset == 0 ? step - 1 : step + 1;
        if (!HasStep(neighborStep))
            return own;

        var neighbor = GetWallNormal(neighborStep, corner with { RingOffset = 1 - corner.RingOffset }, own);
        return Vector3.Dot(own, neighbor) < _smoothCos ? own : Normalize(own + neighbor, own);
    }

    /** The normal of the wall of one step at a corner, from the direction of the outline and that of the movement. */
    private Vector3 GetWallNormal(int step, in Corner corner, Vector3 fallback)
    {
        var from = GetRing(step);
        var to = GetRing(step + 1);
        var ring = corner.RingOffset == 0 ? from : to;
        if (ring.IsCollapsed)
            ring = corner.RingOffset == 0 ? to : from;

        var movement = to.Place(corner.Position) - from.Place(corner.Position);

        // Points on an axis don't move, but the other end of their edge does
        if (IsOnAxis(corner.Position))
            movement = to.Place(corner.OppositePosition) - from.Place(corner.OppositePosition);

        var outline = ring.AxisX * -corner.Normal.Y + ring.AxisY * corner.Normal.X;
        var normal = Vector3.Cross(outline, movement);
        return Normalize(_settings.MovesForward ? normal : -normal, fallback);
    }

    private void AddCap(in SweptProfile.Section section, bool isStart)
    {
        var step = isStart ? 0 : _stepCount;
        var ring = GetRing(step);
        if (ring.IsCollapsed)
            return;

        // The cap looks away from the solid
        var isReversed = isStart == _settings.MovesForward;
        var normal = Normalize(Vector3.Cross(ring.AxisX, ring.AxisY), Vector3.UnitZ);
        if (isReversed)
            normal = -normal;

        var geometry = _profile.Geometry;
        var size = MathF.Max(MathF.Max(section.Max.X - section.Min.X, section.Max.Y - section.Min.Y), 1e-12f);
        _capPoints.Clear();
        for (var index = section.FaceStart; index < section.FaceStart + section.FaceCount; index++)
        {
            var face = _profile.Faces[index];
            var start = geometry.PrimitiveVertexOffsets[face];
            var end = geometry.PrimitiveVertexOffsets[face + 1];
            for (var offset = 0; offset < end - start; offset++)
            {
                var vertex = isReversed ? end - 1 - offset : start + offset;
                var source = geometry.VertexPoints[vertex];
                var position = ToSection(geometry.Positions[source]);
                _corners.Add(GetCapPoint(section, step, source, ring, position));
                _vertexSources.Add(vertex);
                _normals.Add(normal);
                _texCoords.Add((position - section.Min) / size);
            }

            EndFace(face, isSide: 0, isStartCap: isStart ? 1 : 0, isEndCap: isStart ? 0 : 1);
        }
    }

    private int GetCapPoint(in SweptProfile.Section section, int step, int source, in Ring ring, Vector2 position)
    {
        var local = _localIndices[source];
        if (local < section.PointCount && _profile.OutlinePoints[section.PointStart + local] == source)
            return GetPointId(step, local);

        if (_capPoints.TryGetValue(source, out var point))
            return point;

        point = _positions.Count;
        _positions.Add(ring.Place(position));
        _pointSources.Add(source);
        _capPoints[source] = point;
        return point;
    }

    /** Steps outside of the part exist if there are more rings, which continue its surface. */
    private bool HasStep(int step)
    {
        return IsRingLoop || (_firstRing + step >= 0 && _firstRing + step + 1 < Rings.Count);
    }

    private Ring GetRing(int step)
    {
        var index = _firstRing + step;
        return Rings[IsRingLoop ? (index + Rings.Count) % Rings.Count : index];
    }

    private int GetPointId(int step, int localIndex) => _pointIds[step * _pointsPerRing + localIndex];

    /** A profile that lies on the axis or shrinks to nothing leaves points without a face. */
    private void RemoveUnusedPoints()
    {
        if (_pointRemap.Length < _positions.Count)
            _pointRemap = new int[_positions.Count];

        Array.Clear(_pointRemap, 0, _positions.Count);
        foreach (var point in _corners)
            _pointRemap[point] = 1;

        var kept = 0;
        for (var point = 0; point < _positions.Count; point++)
        {
            if (_pointRemap[point] == 0)
                continue;

            _pointRemap[point] = kept;
            _positions[kept] = _positions[point];
            _pointSources[kept] = _pointSources[point];
            kept++;
        }

        if (kept == _positions.Count)
            return;

        _positions.RemoveRange(kept, _positions.Count - kept);
        _pointSources.RemoveRange(kept, _pointSources.Count - kept);
        for (var index = 0; index < _corners.Count; index++)
            _corners[index] = _pointRemap[_corners[index]];
    }

    private void RemoveStaleAttributes(GeometryAttributes output, GeometryAttributes profileSource)
    {
        for (var index = output.Count - 1; index >= 0; index--)
        {
            var attribute = output[index];
            if (attribute is GeometryAttribute<float> { Domain: AttributeDomain.Primitive } marks && IsMark(attribute.Name))
            {
                // Marks are only raised, so those of the last update have to go
                marks.Resize(_faceSources.Count);
                Array.Clear(marks.Values);
                continue;
            }

            var isWritten = attribute.Domain == AttributeDomain.Vertex
                            && attribute.Name is GeometryAttributeNames.Normal or GeometryAttributeNames.TexCoord;
            var source = attribute.Domain == AttributeDomain.Part ? profileSource : _profile.Geometry.Attributes;
            if (!isWritten && !GeometryAttributeCleanup.Contains(source, attribute))
                output.Remove(attribute.Name, attribute.Domain);
        }
    }

    private bool IsMark(string name)
    {
        foreach (var mark in _marks)
        {
            if (mark.Length > 0 && string.Equals(mark, name, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private void CarryAttributes(Geometry target, Geometry profileSource)
    {
        var source = _profile.Geometry.Attributes;
        FillCopies(_stencil, _pointSources);
        _stencil.Apply(source, target.Attributes, AttributeDomain.Point);
        FillCopies(_stencil, _faceSources);
        _stencil.Apply(source, target.Attributes, AttributeDomain.Primitive, _marks);
        FillCopies(_stencil, _partSources);
        if (profileSource.Parts.Length > 0)
            _stencil.Apply(profileSource.Attributes, target.Attributes, AttributeDomain.Part);

        FillCopies(_stencil, _vertexSources);
        _stencil.Apply(source, target.Attributes, AttributeDomain.Vertex, _writtenVertexAttributes);
        _normals.CopyTo(target.Attributes.GetOrCreate<Vector3>(GeometryAttributeNames.Normal, AttributeDomain.Vertex, _corners.Count).Values);

        // Walls always get coordinates along the way; caps keep those of the profile, e.g. of a slice
        var texCoords = target.Attributes.GetOrCreate<Vector2>(GeometryAttributeNames.TexCoord, AttributeDomain.Vertex, _corners.Count).Values;
        _texCoords.CopyTo(texCoords);
        if (source.TryGet<Vector2>(GeometryAttributeNames.TexCoord, AttributeDomain.Vertex, out var profileTexCoords))
        {
            for (var face = 0; face < _isSide.Count; face++)
            {
                if (_isSide[face] > 0)
                    continue;

                for (var vertex = _offsets[face]; vertex < _offsets[face + 1]; vertex++)
                    texCoords[vertex] = profileTexCoords.Values[_vertexSources[vertex]];
            }
        }

        _edges.Carry(_profile.FilledArea, target, _pointSources);
    }

    private static void FillCopies(GeometryAttributeStencil stencil, List<int> sources)
    {
        stencil.Clear();
        foreach (var source in sources)
            stencil.AddCopy(source);
    }

    private static Vector2 ToSection(Vector3 position) => new(position.X, position.Y);

    private static Vector3 Normalize(Vector3 vector, Vector3 fallback)
    {
        var length = vector.Length();
        return length > 1e-18f ? vector / length : fallback;
    }

    /// <summary>A corner of a wall, before it is known whether it survives the merging of points.</summary>
    /// <param name="OppositePosition">The other end of its outline edge.</param>
    /// <param name="RingOffset">0 on the ring where the step starts, 1 where it ends.</param>
    private readonly record struct Corner(int Point, int Vertex, Vector2 Position, Vector2 OppositePosition, Vector2 Normal, int RingOffset,
                                          Vector2 TexCoord);

    /** Beyond this, a wrong parameter is more likely than a use for it, and memory would run out soon. */
    private const int MaxPointCount = 5_000_000;

    private static readonly string[] _writtenVertexAttributes = [GeometryAttributeNames.Normal, GeometryAttributeNames.TexCoord];

    private SweptProfile _profile = new();
    private Settings _settings;
    private float _smoothCos;
    private int _firstRing;
    private int _stepCount;
    private bool _isClosed;

    /** Per point of the profile: its index within a ring. Only valid for the points of the current section. */
    private int[] _localIndices = [];

    /** Per ring and point in it: the output point. */
    private int[] _pointIds = [];
    private int _pointsPerRing;
    private int[] _pointRemap = [];
    private readonly List<Corner> _face = [];
    private readonly Dictionary<int, int> _capPoints = [];

    private readonly List<Vector3> _positions = [];
    private readonly List<int> _pointSources = [];
    private readonly List<int> _corners = [];
    private readonly List<int> _vertexSources = [];
    private readonly List<Vector3> _normals = [];
    private readonly List<Vector2> _texCoords = [];
    private readonly List<int> _offsets = [0];
    private readonly List<int> _faceSources = [];
    private readonly List<float> _isSide = [];
    private readonly List<float> _isStartCap = [];
    private readonly List<float> _isEndCap = [];
    private readonly List<PrimitivePart> _parts = [];
    private readonly List<int> _partSources = [];
    private readonly string[] _marks = [string.Empty, string.Empty, string.Empty];
    private readonly GeometryAttributeStencil _stencil = new();
    private readonly GeometryEdgeCarrier _edges = new();
}
