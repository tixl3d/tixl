#nullable enable
using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading;
using T3.Core.DataTypes;
using T3.Core.Logging;

namespace Lib.Utils.Solids;

/// <summary>
/// Combines geometries as solids. Faces that a cut leaves whole stay the polygons they were, others are cut to one or
/// more polygons, and all take their attributes from the source. Solids that grow together become one part. Reuse one
/// per op.
/// </summary>
internal sealed class GeometryBoolean
{
    /// <summary>What kept the last result from being complete. Empty if nothing did.</summary>
    public string StatusMessage { get; private set; } = string.Empty;

    /// <param name="target">Overwritten. Must not be one of the sources.</param>
    /// <param name="sources">Polygons only, none of them empty. The first one is combined with all others.</param>
    /// <param name="othersAttribute">Primitive attribute that is 1 on faces of the other sources. Empty for none.</param>
    /// <returns>False if nothing could be computed; the target is then undefined.</returns>
    public bool Build(Geometry target, IReadOnlyList<Geometry> sources, SolidOperations operation, string othersAttribute,
                      Action<float> reportProgress, CancellationToken token)
    {
        _operation = operation;
        _combined = _combiner.Combine(sources);
        _firstSource = sources[0];
        _primitiveEnds.Clear();
        var primitiveCount = 0;
        foreach (var source in sources)
        {
            primitiveCount += source.PrimitiveCount;
            _primitiveEnds.Add(primitiveCount);
        }

        SolidMesh mesh;
        try
        {
            _solids.Extract(_combined, _primitiveEnds);
            token.ThrowIfCancellationRequested();
            if (!UpdateStatus(sources.Count))
                return false;

            mesh = SolidKernel.Compute(_solids.Solids, operation, progress => reportProgress(0.1f + 0.7f * progress), token);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            StatusMessage = $"The solids can't be combined: {exception.Message}";
            Log.Debug($"Computing a boolean failed: {exception}");
            return false;
        }

        reportProgress(0.8f);
        CollectFaceTriangles(mesh);
        FindFlippedFaces(mesh);
        JoinUntouchedFaces(mesh);
        _corners.Clear();
        _polygons.Clear();
        for (var face = 0; face < _solids.Faces.Count; face++)
            AddFace(mesh, face);

        RemoveStraightCorners(mesh);
        token.ThrowIfCancellationRequested();
        AddOpenPieces(mesh);
        AssignParts(mesh);
        WriteTopology(target, mesh);
        WriteAttributes(target, othersAttribute);
        return true;
    }

    /** Returns false if the operation would have no effect or no meaning. */
    private bool UpdateStatus(int sourceCount)
    {
        var openOthers = 0;
        var otherSolids = 0;
        for (var index = 1; index < sourceCount; index++)
        {
            openOthers += _solids.OpenPieceCounts[index];
            otherSolids += _solids.Solids[index].Count;
        }

        var openPieces = _solids.OpenPieceCounts[0];
        StatusMessage = string.Empty;
        if (_solids.Solids[0].Count == 0)
        {
            StatusMessage = "Geometry has no closed surface, so it isn't a solid. It stays unchanged.";
            return false;
        }

        if (sourceCount > 1 && otherSolids == 0)
        {
            StatusMessage = "The other geometries have no closed surface, so they aren't solids. Geometry stays unchanged.";
            return false;
        }

        if (openPieces > 0)
            StatusMessage = $"Open pieces of Geometry that stay unchanged, because they aren't solids: {openPieces}. ";

        if (openOthers > 0)
            StatusMessage += $"Open pieces of the other geometries that are ignored: {openOthers}.";

        StatusMessage = StatusMessage.TrimEnd();
        return true;
    }

    #region faces
    /** Sorts the triangles by the face they come from. */
    private void CollectFaceTriangles(SolidMesh mesh)
    {
        var faceCount = _solids.Faces.Count;
        _faceStarts = new int[faceCount + 1];
        foreach (var face in mesh.Faces)
            _faceStarts[face + 1]++;

        for (var face = 0; face < faceCount; face++)
            _faceStarts[face + 1] += _faceStarts[face];

        _faceTriangles = new int[mesh.TriangleCount];
        var next = (int[])_faceStarts.Clone();
        for (var triangle = 0; triangle < mesh.TriangleCount; triangle++)
            _faceTriangles[next[mesh.Faces[triangle]]++] = triangle;
    }

    /** Subtracting turns the faces of the other solids around, because they now look into the hole. */
    private void FindFlippedFaces(SolidMesh mesh)
    {
        var faces = _solids.Faces;
        _isFaceFlipped = new bool[faces.Count];
        for (var face = 0; face < faces.Count; face++)
        {
            if (_faceStarts[face] == _faceStarts[face + 1])
                continue;

            var normal = Vector3.Zero;
            for (var index = _faceStarts[face]; index < _faceStarts[face + 1]; index++)
            {
                var triangle = _faceTriangles[index] * 3;
                normal += GetAreaNormal(mesh.Positions[mesh.Triangles[triangle]], mesh.Positions[mesh.Triangles[triangle + 1]],
                                        mesh.Positions[mesh.Triangles[triangle + 2]]);
            }

            var sourceNormal = Vector3.Zero;
            for (var index = faces[face].TriangleStart; index < faces[face].TriangleStart + faces[face].TriangleCount; index++)
            {
                var triangle = _solids.Triangles[index];
                sourceNormal += GetAreaNormal(SourcePosition(triangle.A), SourcePosition(triangle.B), SourcePosition(triangle.C));
            }

            _isFaceFlipped[face] = Vector3.Dot(normal, sourceNormal) < 0;
        }
    }

    /// <summary>
    /// A polygon that isn't flat takes part as triangles, each with a face of its own. If all of them are still there and
    /// uncut, they become one polygon again.
    /// </summary>
    private void JoinUntouchedFaces(SolidMesh mesh)
    {
        var faces = _solids.Faces;
        _isPrimitiveUntouched = new bool[_combined.PrimitiveCount];
        for (var primitive = 0; primitive < _combined.PrimitiveCount; primitive++)
        {
            var start = _solids.PrimitiveFaces[primitive];
            var end = _solids.PrimitiveFaces[primitive + 1];
            if (end - start < 2)
                continue;

            var isUntouched = true;
            for (var face = start; face < end && isUntouched; face++)
            {
                isUntouched = _faceStarts[face + 1] - _faceStarts[face] == 1
                              && HasCornersOf(mesh, _faceTriangles[_faceStarts[face]], _solids.Triangles[faces[face].TriangleStart]);
            }

            _isPrimitiveUntouched[primitive] = isUntouched;
        }
    }

    private bool HasCornersOf(SolidMesh mesh, int triangle, SolidExtractor.SourceTriangle source)
    {
        for (var corner = 0; corner < 3; corner++)
        {
            var position = mesh.Positions[mesh.Triangles[triangle * 3 + corner]];
            if (position != SourcePosition(source.A) && position != SourcePosition(source.B) && position != SourcePosition(source.C))
                return false;
        }

        return true;
    }

    private void AddFace(SolidMesh mesh, int face)
    {
        var primitive = _solids.Faces[face].Primitive;
        var end = _faceStarts[face + 1];
        if (_isPrimitiveUntouched[primitive])
        {
            // Its triangles are next to each other, because faces are numbered by primitive
            if (face != _solids.PrimitiveFaces[primitive])
                return;

            end = _faceStarts[_solids.PrimitiveFaces[primitive + 1]];
        }

        var start = _faceStarts[face];
        if (start == end)
            return;

        _sourceCorners.Clear();
        _edgeTriangles.Clear();
        for (var index = start; index < end; index++)
        {
            var triangle = _faceTriangles[index];
            for (var corner = 0; corner < 3; corner++)
                _edgeTriangles[GetEdge(mesh, triangle, corner)] = triangle;
        }

        // Pieces of a face that was cut apart become separate polygons
        _openTriangles.Clear();
        for (var index = start; index < end; index++)
            _openTriangles.Add(_faceTriangles[index]);

        for (var index = start; index < end; index++)
        {
            if (!_openTriangles.Contains(_faceTriangles[index]))
                continue;

            CollectRegion(mesh, _faceTriangles[index]);
            if (TryTraceOutline(mesh))
            {
                AddPolygon(mesh, face);
                continue;
            }

            // With a hole inside or touching itself, it has to be split
            foreach (var triangle in _region)
                _openTriangles.Add(triangle);

            foreach (var triangle in _region)
            {
                if (!_openTriangles.Contains(triangle))
                    continue;

                GrowSimplePolygon(mesh, triangle);
                AddPolygon(mesh, face);
            }
        }
    }

    /** The triangles of the face connected to the first one. Removes them from the open ones. */
    private void CollectRegion(SolidMesh mesh, int firstTriangle)
    {
        _region.Clear();
        _region.Add(firstTriangle);
        _openTriangles.Remove(firstTriangle);
        for (var index = 0; index < _region.Count; index++)
        {
            for (var corner = 0; corner < 3; corner++)
            {
                var (a, b) = GetEdge(mesh, _region[index], corner);
                if (_edgeTriangles.TryGetValue((b, a), out var neighbor) && _openTriangles.Remove(neighbor))
                    _region.Add(neighbor);
            }
        }
    }

    /** Returns false if the region has more than one outline or an outline that touches itself. */
    private bool TryTraceOutline(SolidMesh mesh)
    {
        _nextPoints.Clear();
        var first = -1;
        foreach (var triangle in _region)
        {
            for (var corner = 0; corner < 3; corner++)
            {
                var (a, b) = GetEdge(mesh, triangle, corner);
                if (_edgeTriangles.ContainsKey((b, a)))
                    continue;

                if (!_nextPoints.TryAdd(a, b))
                    return false;

                if (first < 0)
                    first = a;
            }
        }

        _outline.Clear();
        if (first < 0)
            return false;

        var point = first;
        do
        {
            _outline.Add(point);
            if (!_nextPoints.TryGetValue(point, out point) || _outline.Count > _nextPoints.Count)
                return false;
        }
        while (point != first);

        return _outline.Count == _nextPoints.Count;
    }

    /** Adds neighboring triangles as long as the outline stays simple, so no hole gets enclosed. */
    private void GrowSimplePolygon(SolidMesh mesh, int firstTriangle)
    {
        _outline.Clear();
        _outlinePoints.Clear();
        _openTriangles.Remove(firstTriangle);
        for (var corner = 0; corner < 3; corner++)
        {
            _outline.Add(mesh.Triangles[firstTriangle * 3 + corner]);
            _outlinePoints.Add(_outline[corner]);
        }

        var stepsWithoutChange = 0;
        var index = 0;
        while (stepsWithoutChange < _outline.Count)
        {
            var a = _outline[index % _outline.Count];
            var b = _outline[(index + 1) % _outline.Count];
            if (!_edgeTriangles.TryGetValue((b, a), out var neighbor) || !_openTriangles.Contains(neighbor))
            {
                index++;
                stepsWithoutChange++;
                continue;
            }

            var opposite = GetOppositePoint(mesh, neighbor, a, b);
            if (!_outlinePoints.Contains(opposite))
            {
                _outline.Insert(index % _outline.Count + 1, opposite);
                _outlinePoints.Add(opposite);
            }
            else if (_outline.Count > 3 && _outline[(index + 2) % _outline.Count] == opposite)
            {
                // Fills the notch between two edges of the outline
                _outlinePoints.Remove(b);
                _outline.RemoveAt((index + 1) % _outline.Count);
            }
            else if (_outline.Count > 3 && _outline[(index + _outline.Count - 1) % _outline.Count] == opposite)
            {
                _outlinePoints.Remove(a);
                _outline.RemoveAt(index % _outline.Count);
            }
            else
            {
                index++;
                stepsWithoutChange++;
                continue;
            }

            _openTriangles.Remove(neighbor);
            index %= _outline.Count;
            stepsWithoutChange = 0;
        }
    }

    private static int GetOppositePoint(SolidMesh mesh, int triangle, int a, int b)
    {
        for (var corner = 0; corner < 3; corner++)
        {
            var point = mesh.Triangles[triangle * 3 + corner];
            if (point != a && point != b)
                return point;
        }

        return -1;
    }

    private void AddPolygon(SolidMesh mesh, int face)
    {
        _polygons.Add(new Polygon(_solids.Faces[face].Primitive, _corners.Count, _outline.Count));
        foreach (var point in _outline)
            _corners.Add(FindSource(mesh.Positions[point], point, face));
    }

    /// <summary>Where a position is on the source face, as weights of three of its vertices.</summary>
    private Corner FindSource(Vector3 position, int point, int face)
    {
        var (primitive, triangleStart, triangleCount) = _solids.Faces[face];
        if (_sourceCorners.Count == 0)
        {
            for (var vertex = _combined.PrimitiveVertexOffsets[primitive]; vertex < _combined.PrimitiveVertexOffsets[primitive + 1]; vertex++)
                _sourceCorners.TryAdd(SourcePosition(vertex), vertex);
        }

        if (_sourceCorners.TryGetValue(position, out var source))
            return new Corner(point, source, source, source, 1, 0, 0);

        if (_isPrimitiveUntouched[primitive])
            triangleCount = _solids.PrimitiveFaces[primitive + 1] - _solids.PrimitiveFaces[primitive];

        var best = new Corner(point, 0, 0, 0, 1, 0, 0);
        var bestInside = float.MinValue;
        for (var index = triangleStart; index < triangleStart + triangleCount; index++)
        {
            var triangle = _solids.Triangles[index];
            var a = SourcePosition(triangle.A);
            var toB = SourcePosition(triangle.B) - a;
            var toC = SourcePosition(triangle.C) - a;
            var normal = Vector3.Cross(toB, toC);
            var area = normal.LengthSquared();
            if (area <= 0)
                continue;

            var offset = position - a;
            var weightB = Vector3.Dot(Vector3.Cross(offset, toC), normal) / area;
            var weightC = Vector3.Dot(Vector3.Cross(toB, offset), normal) / area;
            var weightA = 1 - weightB - weightC;
            var inside = MathF.Min(weightA, MathF.Min(weightB, weightC));
            if (inside <= bestInside)
                continue;

            bestInside = inside;
            weightA = GetCleanWeight(weightA);
            weightB = GetCleanWeight(weightB);
            weightC = GetCleanWeight(weightC);
            var sum = weightA + weightB + weightC;
            best = new Corner(point, triangle.A, triangle.B, triangle.C, weightA / sum, weightB / sum, weightC / sum);
        }

        // Only faces without any area have no triangle to interpolate on
        if (bestInside > float.MinValue)
            return best;

        var first = _solids.Triangles[triangleStart].A;
        return new Corner(point, first, first, first, 1, 0, 0);
    }

    /** Points on an edge must not take anything from the corner across. */
    private static float GetCleanWeight(float weight) => weight < 1e-5f ? 0 : weight;

    private static (int, int) GetEdge(SolidMesh mesh, int triangle, int corner)
    {
        return (mesh.Triangles[triangle * 3 + corner], mesh.Triangles[triangle * 3 + (corner + 1) % 3]);
    }
    #endregion

    /** Drops new points in the middle of a straight edge between two polygons. Merging solids that touch can leave them. */
    private void RemoveStraightCorners(SolidMesh mesh)
    {
        _straightCounts.Clear();
        foreach (var polygon in _polygons)
        {
            for (var offset = 0; offset < polygon.Count; offset++)
            {
                var corner = _corners[polygon.Start + offset];
                var isRemovable = !corner.IsSourceVertex && IsStraight(mesh, polygon, offset);
                var count = _straightCounts.GetValueOrDefault(corner.Point);
                _straightCounts[corner.Point] = isRemovable && count >= 0 ? count + 1 : NotRemovable;
            }
        }

        // A polygon needs three corners, so narrow ones can make points stay that their neighbors would drop
        bool hasChanged;
        do
        {
            hasChanged = false;
            foreach (var polygon in _polygons)
            {
                var remaining = 0;
                for (var offset = 0; offset < polygon.Count; offset++)
                    remaining += IsRemoved(_corners[polygon.Start + offset]) ? 0 : 1;

                if (remaining >= 3 || remaining == polygon.Count)
                    continue;

                hasChanged = true;
                for (var offset = 0; offset < polygon.Count; offset++)
                    _straightCounts[_corners[polygon.Start + offset].Point] = NotRemovable;
            }
        }
        while (hasChanged);

        var target = 0;
        for (var index = 0; index < _polygons.Count; index++)
        {
            var polygon = _polygons[index];
            var start = target;
            for (var offset = 0; offset < polygon.Count; offset++)
            {
                var corner = _corners[polygon.Start + offset];
                if (!IsRemoved(corner))
                    _corners[target++] = corner;
            }

            _polygons[index] = polygon with { Start = start, Count = target - start };
        }

        _corners.RemoveRange(target, _corners.Count - target);
        return;

        bool IsRemoved(in Corner corner) => _straightCounts[corner.Point] == 2;
    }

    private bool IsStraight(SolidMesh mesh, Polygon polygon, int offset)
    {
        var previous = mesh.Positions[_corners[polygon.Start + (offset + polygon.Count - 1) % polygon.Count].Point];
        var next = mesh.Positions[_corners[polygon.Start + (offset + 1) % polygon.Count].Point];
        var toCorner = mesh.Positions[_corners[polygon.Start + offset].Point] - previous;
        var toNext = next - previous;
        var length = toNext.Length();
        var along = Vector3.Dot(toCorner, toNext);
        return length > 0 && along > 0 && along < length * length
               && Vector3.Cross(toCorner, toNext).Length() <= _solids.Tolerance * StraightTolerance * length;
    }

    /** Pieces of the first source that aren't solids stay as they are. */
    private void AddOpenPieces(SolidMesh mesh)
    {
        _openPoints.Clear();
        for (var primitive = 0; primitive < _primitiveEnds[0]; primitive++)
        {
            if (!_solids.IsOpenPrimitive[primitive])
                continue;

            var start = _combined.PrimitiveVertexOffsets[primitive];
            var end = _combined.PrimitiveVertexOffsets[primitive + 1];
            _polygons.Add(new Polygon(primitive, _corners.Count, end - start));
            for (var vertex = start; vertex < end; vertex++)
            {
                var source = _combined.VertexPoints[vertex];
                if (!_openPoints.TryGetValue(source, out var point))
                {
                    point = mesh.Positions.Count;
                    mesh.Positions.Add(_combined.Positions[source]);
                    _openPoints[source] = point;
                }

                _corners.Add(new Corner(point, vertex, vertex, vertex, 1, 0, 0));
            }
        }
    }

    #region parts
    /// <summary>
    /// Every connected piece of the result belongs to the parts its faces come from, which it joins to one. A cut
    /// belongs to the part it is in, so the faces of the other solids have no say there.
    /// </summary>
    private void AssignParts(SolidMesh mesh)
    {
        _primitiveParts = new int[_combined.PrimitiveCount];
        for (var part = 0; part < _combined.Parts.Length; part++)
        {
            var range = _combined.Parts[part];
            Array.Fill(_primitiveParts, part, range.PrimitiveStart, range.PrimitiveCount);
        }

        _pieces.Reset(mesh.Positions.Count);
        foreach (var polygon in _polygons)
        {
            for (var corner = polygon.Start + 1; corner < polygon.Start + polygon.Count; corner++)
                _pieces.Join(_corners[polygon.Start].Point, _corners[corner].Point);
        }

        _parts.Reset(Math.Max(1, _combined.Parts.Length));
        _pieceParts.Clear();
        foreach (var polygon in _polygons)
        {
            if (!OwnsPart(polygon.Primitive))
                continue;

            var piece = _pieces.Find(_corners[polygon.Start].Point);
            var part = _primitiveParts[polygon.Primitive];
            if (!_pieceParts.TryAdd(piece, part))
                _parts.Join(_pieceParts[piece], part);
        }

        // What is left are cavities and solids that lie completely within another one
        foreach (var polygon in _polygons)
        {
            var corner = _corners[polygon.Start];
            var piece = _pieces.Find(corner.Point);
            if (!_pieceParts.ContainsKey(piece))
                _pieceParts[piece] = FindPartAround(mesh.Positions[corner.Point]);
        }
    }

    private bool OwnsPart(int primitive) => _operation == SolidOperations.Union || primitive < _primitiveEnds[0];

    /** The smallest part of the first source whose bounds contain the position. */
    private int FindPartAround(Vector3 position)
    {
        var best = 0;
        var bestSize = float.MaxValue;
        for (var part = 0; part < _combined.Parts.Length; part++)
        {
            var range = _combined.Parts[part];
            if (range.PrimitiveStart >= _primitiveEnds[0])
                break;

            var min = new Vector3(float.MaxValue);
            var max = new Vector3(float.MinValue);
            var end = _combined.PrimitiveVertexOffsets[range.PrimitiveStart + range.PrimitiveCount];
            for (var vertex = _combined.PrimitiveVertexOffsets[range.PrimitiveStart]; vertex < end; vertex++)
            {
                min = Vector3.Min(min, SourcePosition(vertex));
                max = Vector3.Max(max, SourcePosition(vertex));
            }

            var size = (max - min).LengthSquared();
            if (size >= bestSize || Vector3.Min(min, position) != min || Vector3.Max(max, position) != max)
                continue;

            best = part;
            bestSize = size;
        }

        return best;
    }

    private int GetPart(Polygon polygon) => _parts.Find(_pieceParts[_pieces.Find(_corners[polygon.Start].Point)]);
    #endregion

    #region output
    private void WriteTopology(Geometry target, SolidMesh mesh)
    {
        // Parts are ranges of primitives, so polygons are sorted by part
        var partCount = Math.Max(1, _combined.Parts.Length);
        var partStarts = new int[partCount + 1];
        foreach (var polygon in _polygons)
            partStarts[GetPart(polygon) + 1]++;

        for (var part = 0; part < partCount; part++)
            partStarts[part + 1] += partStarts[part];

        var next = (int[])partStarts.Clone();
        _order = new int[_polygons.Count];
        for (var index = 0; index < _polygons.Count; index++)
            _order[next[GetPart(_polygons[index])]++] = index;

        // Points in the order they are used. Some of the mesh can be left over inside of polygons.
        var pointMap = new int[mesh.Positions.Count];
        Array.Fill(pointMap, -1);
        _points.Clear();
        target.Resize(0, _polygons.Count, _corners.Count);
        var vertexCount = 0;
        for (var index = 0; index < _order.Length; index++)
        {
            var polygon = _polygons[_order[index]];
            target.PrimitiveVertexOffsets[index] = vertexCount;
            for (var offset = 0; offset < polygon.Count; offset++)
            {
                var cornerIndex = polygon.Start + offset;
                var corner = _corners[cornerIndex];
                var point = pointMap[corner.Point];
                if (point < 0)
                {
                    point = _points.Count;
                    pointMap[corner.Point] = point;
                    _points.Add(cornerIndex);
                }
                else if (!_corners[_points[point]].IsSourceVertex && corner.IsSourceVertex)
                {
                    // Another face can still have the original point where this one only has a cut
                    _points[point] = cornerIndex;
                }

                target.VertexPoints[vertexCount++] = point;
            }
        }

        target.PrimitiveVertexOffsets[_polygons.Count] = vertexCount;
        target.SetAllPrimitiveKinds(PrimitiveKinds.Polygon);
        target.Positions = new Vector3[_points.Count];
        for (var point = 0; point < _points.Count; point++)
            target.Positions[point] = mesh.Positions[_corners[_points[point]].Point];

        WriteParts(target, partStarts);
        target.InvalidateTopologyCaches();
    }

    private void WriteParts(Geometry target, int[] partStarts)
    {
        _partStencil.Clear();
        if (_combined.Parts.Length == 0)
        {
            target.Parts = [];
            return;
        }

        var parts = new List<PrimitivePart>();
        for (var part = 0; part < _combined.Parts.Length; part++)
        {
            var count = partStarts[part + 1] - partStarts[part];
            if (count == 0)
                continue;

            var isJoined = false;
            for (var other = part + 1; other < _combined.Parts.Length && !isJoined; other++)
                isJoined = _parts.Find(other) == part;

            parts.Add(_combined.Parts[part] with
                          {
                              PrimitiveStart = partStarts[part],
                              PrimitiveCount = count,
                              Pivot = isJoined ? GetCenter(target, partStarts[part], partStarts[part + 1]) : _combined.Parts[part].Pivot,
                          });
            _partStencil.AddCopy(part);
        }

        target.Parts = parts.ToArray();
    }

    private static Vector3 GetCenter(Geometry geometry, int primitiveStart, int primitiveEnd)
    {
        var min = new Vector3(float.MaxValue);
        var max = new Vector3(float.MinValue);
        for (var vertex = geometry.PrimitiveVertexOffsets[primitiveStart]; vertex < geometry.PrimitiveVertexOffsets[primitiveEnd]; vertex++)
        {
            var position = geometry.Positions[geometry.VertexPoints[vertex]];
            min = Vector3.Min(min, position);
            max = Vector3.Max(max, position);
        }

        return (min + max) * 0.5f;
    }

    private void WriteAttributes(Geometry target, string othersAttribute)
    {
        _pointStencil.Clear();
        _pointSources.Clear();
        foreach (var cornerIndex in _points)
        {
            var corner = _corners[cornerIndex];
            Push(_pointStencil, corner with
                                    {
                                        A = _combined.VertexPoints[corner.A], B = _combined.VertexPoints[corner.B], C = _combined.VertexPoints[corner.C],
                                    });
            _pointSources.Add(corner.IsSourceVertex ? _combined.VertexPoints[corner.A] : NoSource);
        }

        _vertexStencil.Clear();
        _primitiveStencil.Clear();
        var marks = new float[_order.Length];
        for (var index = 0; index < _order.Length; index++)
        {
            var polygon = _polygons[_order[index]];
            _primitiveStencil.AddCopy(polygon.Primitive);
            marks[index] = polygon.Primitive < _primitiveEnds[0] ? 0 : 1;
            for (var offset = 0; offset < polygon.Count; offset++)
                Push(_vertexStencil, _corners[polygon.Start + offset]);
        }

        target.Attributes.Clear();
        _pointStencil.Apply(_combined.Attributes, target.Attributes, AttributeDomain.Point);
        _vertexStencil.Apply(_combined.Attributes, target.Attributes, AttributeDomain.Vertex);
        _primitiveStencil.Apply(_combined.Attributes, target.Attributes, AttributeDomain.Primitive);
        _partStencil.Apply(_combined.Attributes, target.Attributes, AttributeDomain.Part);

        // The points of the first source keep their numbers when geometries are combined
        _edges.Carry(_firstSource, target, _pointSources);
        FlipNormals(target);
        GeometryFaceMarks.Add(target, othersAttribute, marks);
    }

    private static void Push(GeometryAttributeStencil stencil, in Corner corner)
    {
        stencil.Begin();
        stencil.Push(corner.A, corner.WeightA);
        if (corner.WeightB > 0)
            stencil.Push(corner.B, corner.WeightB);

        if (corner.WeightC > 0)
            stencil.Push(corner.C, corner.WeightC);
    }

    /** Normals on points are left out: a point can be shared by faces that were turned around and others that weren't. */
    private void FlipNormals(Geometry target)
    {
        for (var index = 0; index < target.Attributes.Count; index++)
        {
            if (target.Attributes[index] is not GeometryAttribute<Vector3> { TypeInfo: AttributeTypeInfos.Normal } normals
                || normals.Domain is not (AttributeDomain.Vertex or AttributeDomain.Primitive))
                continue;

            for (var primitive = 0; primitive < _order.Length; primitive++)
            {
                var source = _polygons[_order[primitive]].Primitive;
                if (_solids.IsOpenPrimitive[source] || !_isFaceFlipped[GetFirstUsedFace(source)])
                    continue;

                if (normals.Domain == AttributeDomain.Primitive)
                {
                    normals.Values[primitive] = -normals.Values[primitive];
                    continue;
                }

                for (var vertex = target.PrimitiveVertexOffsets[primitive]; vertex < target.PrimitiveVertexOffsets[primitive + 1]; vertex++)
                    normals.Values[vertex] = -normals.Values[vertex];
            }
        }
    }

    /** Only faces with triangles in the result know whether they were flipped; it is the same for a whole primitive. */
    private int GetFirstUsedFace(int primitive)
    {
        var face = _solids.PrimitiveFaces[primitive];
        while (face + 1 < _solids.PrimitiveFaces[primitive + 1] && _faceStarts[face] == _faceStarts[face + 1])
            face++;

        return face;
    }
    #endregion

    private Vector3 SourcePosition(int vertex) => _solids.Positions[_combined.VertexPoints[vertex]];

    private static Vector3 GetAreaNormal(Vector3 a, Vector3 b, Vector3 c) => Vector3.Cross(b - a, c - a);

    /// <param name="Start">Into the corners.</param>
    private readonly record struct Polygon(int Primitive, int Start, int Count);

    /// <param name="Point">In the computed mesh.</param>
    /// <param name="A">Source vertices, weighted.</param>
    private readonly record struct Corner(int Point, int A, int B, int C, float WeightA, float WeightB, float WeightC)
    {
        public bool IsSourceVertex => WeightB == 0 && WeightC == 0 && A == B;
    }

    private const int NotRemovable = -1;

    /** Of the tolerance for equal positions. Several points in a row can add up their distances. */
    private const float StraightTolerance = 0.2f;

    /** Matches no point, so edges at a cut don't take over edge attributes. */
    private const int NoSource = int.MaxValue;

    private readonly GeometryCombiner _combiner = new();
    private readonly SolidExtractor _solids = new();
    private readonly List<int> _primitiveEnds = [];
    private Geometry _combined = null!;
    private Geometry _firstSource = null!;
    private SolidOperations _operation;

    private int[] _faceStarts = [];
    private int[] _faceTriangles = [];
    private bool[] _isFaceFlipped = [];
    private bool[] _isPrimitiveUntouched = [];
    private readonly Dictionary<(int, int), int> _edgeTriangles = [];
    private readonly Dictionary<Vector3, int> _sourceCorners = [];
    private readonly HashSet<int> _openTriangles = [];
    private readonly List<int> _region = [];
    private readonly Dictionary<int, int> _nextPoints = [];
    private readonly List<int> _outline = [];
    private readonly HashSet<int> _outlinePoints = [];
    private readonly List<Corner> _corners = [];
    private readonly List<Polygon> _polygons = [];
    private readonly Dictionary<int, int> _openPoints = [];

    /** Per mesh point the number of polygons in which it lies on a straight edge. */
    private readonly Dictionary<int, int> _straightCounts = [];

    private int[] _primitiveParts = [];
    private readonly DisjointSets _pieces = new();
    private readonly DisjointSets _parts = new();
    private readonly Dictionary<int, int> _pieceParts = [];

    /** Per output primitive its polygon, and per output point the corner that defines it. */
    private int[] _order = [];
    private readonly List<int> _points = [];
    private readonly List<int> _pointSources = [];
    private readonly GeometryAttributeStencil _pointStencil = new();
    private readonly GeometryAttributeStencil _vertexStencil = new();
    private readonly GeometryAttributeStencil _primitiveStencil = new();
    private readonly GeometryAttributeStencil _partStencil = new();
    private readonly GeometryEdgeCarrier _edges = new();
}
