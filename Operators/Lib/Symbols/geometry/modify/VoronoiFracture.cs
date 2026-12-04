#nullable enable annotations
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CDT;
using Lib.Utils;
using T3.Core.Utils;

namespace Lib.geometry.modify;

/// <summary>
/// Fractures a Geometry into Voronoi cells around seed points: one part per
/// cell, built by clipping the mesh against the bisector planes between seeds and
/// capping the cuts. Surface corners keep their interpolated normals; cap faces
/// are flat and marked with IsCut = 1 (mirrored into Selection) for downstream styling.
/// Surface faces keep the primitive attributes of the face they were cut from, and their points and corners
/// interpolate its point and vertex attributes; cap faces and points only on caps get zeros.
/// Cells are computed in parallel; per cell only the planes that can actually reach
/// the cell are applied (nearest seeds first, stop once the bisector lies beyond the
/// cell's bounding radius). Concave faces and faces with bridge slits are split into triangles before
/// clipping, because a cut through a slit can leave surface fragments in empty space.
/// </summary>
[Guid("70d8f2b5-3a41-4c96-8e2d-b09c6f5e1a73")]
[ExportDependencies("CDT.Core.dll")]
internal sealed class VoronoiFracture : Instance<VoronoiFracture>, IProgressProvider
{
    [Output(Guid = "48e5a9c1-d637-4b80-92f4-5c1e8b0d7a26")]
    public readonly Slot<Geometry> Result = new();

    /// <summary>True for one evaluation after Result received a new geometry, e.g. when an async computation finished.</summary>
    [Output(Guid = "1fccc225-942c-42f6-9a1e-5b67fc46f991")]
    public readonly Slot<bool> HasChanged = new();

    public VoronoiFracture()
    {
        Result.UpdateAction = Update;
        HasChanged.UpdateAction = UpdateHasChanged;
    }

    private void UpdateHasChanged(EvaluationContext context) => _resultChange.Update(context, Result, HasChanged);

    private void Update(EvaluationContext context)
    {
        var original = Geometry.GetValue(context);
        var source = original != null ? _polygons.GetPolygons(original) : null;
        if (source == null || source.PrimitiveCount == 0)
        {
            Result.Value = original;
            _resultChange.Mark();
            return;
        }

        // Seed snapshot (separator-aware)
        _seeds.Clear();
        if (Points.GetValue(context) is StructuredList<Point> pointList)
        {
            var elements = pointList.TypedElements;
            for (var i = 0; i < pointList.NumElements; i++)
            {
                if (!Point.IsSeparator(elements[i]))
                    _seeds.Add(elements[i].Position);
            }
        }

        if (_seeds.Count < 2)
        {
            Result.Value = original;
            _resultChange.Mark();
            return;
        }

        var sourceIsClosed = UpdateSourceStats(source);

        var fillInterior = FillInterior.GetValue(context);
        if (Async.GetValue(context))
        {
            var hash = new HashCode();
            // Keyed on the input, not on the polygon subset: that is a new object every frame when the input has curves,
            // which would restart the job each frame so it never finishes
            hash.Add(original!.Version);
            hash.Add(original.GetHashCode());
            hash.Add(fillInterior);
            hash.Add(sourceIsClosed);
            foreach (var seed in _seeds)
            {
                hash.Add(seed);
            }

            // The worker gets its own seed copy - _seeds is refilled on the next Update
            var seeds = _seeds.ToArray();
            var result = _asyncComputation.Update(context, Result, hash.ToHashCode(),
                                                  token =>
                                                  {
                                                      var target = new Geometry();
                                                      Build(target, source, seeds, fillInterior, sourceIsClosed, token);
                                                      return target;
                                                  });
            Result.Value = result != null ? _curves.Combine(result, original) : original;
            if (_asyncComputation.HasNewResult)
                _resultChange.Mark();

            return;
        }

        _asyncComputation.WaitForPending(Result);
        Build(_output, source, _seeds.ToArray(), fillInterior, sourceIsClosed, CancellationToken.None);
        Result.Value = _curves.Combine(_output, original);
        _resultChange.Mark();
    }

    /// <summary>
    /// Cutting a cell out of a solid needs a closed surface to tell inside from outside.
    /// Many scanned or sculpted meshes are open shells, and the fracture then produces
    /// unclosed chunks that are hard to tell from a bug in this operator - so say it once
    /// per input version instead. The answer also decides how far the chunks may be patched:
    /// out of a closed solid every chunk must come out closed, so any gap left is this
    /// operator's own doing and gets filled; out of an open shell a gap may be the input's,
    /// and filling it would invent surface that was never there.
    /// </summary>
    private bool UpdateSourceStats(Geometry source)
    {
        var changed = _sourceStats.UpdateIfChanged(source);
        var isClosed = _sourceStats.BoundaryEdges == 0 && _sourceStats.NonManifoldEdges == 0;
        if (changed && !isClosed)
        {
            Log.Warning($"VoronoiFracture: the input mesh is not a closed solid "
                        + $"({_sourceStats.BoundaryEdges} open edges, {_sourceStats.NonManifoldEdges} non-manifold). "
                        + "Chunks will have holes where the surface is missing.", this);
        }

        return isClosed;
    }

    private void Build(Geometry target, Geometry source, Vector3[] seeds, bool fillInterior, bool sourceIsClosed,
                       CancellationToken token)
    {
        var sourceHasNormals = source.Attributes.TryGet<Vector3>(GeometryAttributeNames.Normal, AttributeDomain.Vertex, out var sourceNormals);

        // Source faces as clip-ready polygons plus a uniform grid, shared read-only by all cells
        var sourceIndex = new SourceIndex(source, sourceHasNormals ? sourceNormals : null);

        // Decides whether a cell that no surface crosses is solid interior (emit its hull) or empty space
        var insideTester = new MeshInsideTester(source);
        // One cell per seed, computed in parallel with per-thread scratch
        var cells = new CellResult[seeds.Length];
        var completed = 0;
        var options = new ParallelOptions { CancellationToken = token };
        Parallel.For(0, seeds.Length, options,
                     () => new CellBuilder(),
                     (seedIndex, _, builder) =>
                     {
                         cells[seedIndex] = builder.BuildCell(sourceIndex, insideTester, seeds, seedIndex, sourceHasNormals,
                                                             sourceIsClosed: sourceIsClosed, fillInterior: fillInterior);
                         var done = Interlocked.Increment(ref completed);
                         _asyncComputation.ReportProgress(done / (float)seeds.Length);
                         return builder;
                     },
                     _ => { });

        token.ThrowIfCancellationRequested();
        // Concatenate in seed order so the result is deterministic
        var totalPoints = 0;
        var totalCorners = 0;
        var totalFaces = 0;
        foreach (var cell in cells)
        {
            totalPoints += cell.Positions.Length;
            totalCorners += cell.Corners.Length;
            totalFaces += cell.FaceOffsets.Length - 1;
        }

        var positions = new Vector3[totalPoints];
        var cornerIndices = new int[totalCorners];
        var faceOffsets = new int[totalFaces + 1];
        var cornerNormals = new Vector3[totalCorners];
        var isCut = new float[totalFaces];
        var parts = new List<PrimitivePart>(seeds.Length);

        var pointBase = 0;
        var cornerBase = 0;
        var faceBase = 0;
        for (var seedIndex = 0; seedIndex < cells.Length; seedIndex++)
        {
            var cell = cells[seedIndex];
            var cellFaces = cell.FaceOffsets.Length - 1;
            if (cellFaces > 0)
                parts.Add(new PrimitivePart(faceBase, cellFaces, seeds[seedIndex], seedIndex, seedIndex));

            Array.Copy(cell.Positions, 0, positions, pointBase, cell.Positions.Length);
            for (var c = 0; c < cell.Corners.Length; c++)
            {
                cornerIndices[cornerBase + c] = cell.Corners[c] + pointBase;
                cornerNormals[cornerBase + c] = cell.Normals[c];
            }

            for (var f = 0; f < cellFaces; f++)
            {
                faceOffsets[faceBase + f + 1] = cell.FaceOffsets[f + 1] + cornerBase;
                isCut[faceBase + f] = cell.IsCap[f] ? 1f : 0f;
            }

            pointBase += cell.Positions.Length;
            cornerBase += cell.Corners.Length;
            faceBase += cellFaces;
        }

        target.Positions = positions;
        target.PrimitiveVertexOffsets = faceOffsets;
        target.SetAllPrimitiveKinds(PrimitiveKinds.Polygon);
        target.VertexPoints = cornerIndices;
        target.Parts = parts.ToArray();
        target.Attributes.Clear();
        CarrySourceAttributes(source, target, cells);

        if (sourceHasNormals)
        {
            var normals = target.Attributes.GetOrCreate<Vector3>(GeometryAttributeNames.Normal, AttributeDomain.Vertex, totalCorners);
            Array.Copy(cornerNormals, normals.Values, totalCorners);
        }

        // IsCut is the lasting mark; Selection mirrors it so downstream ops act on the cuts by default
        var isCutAttribute = target.Attributes.GetOrCreate<float>(GeometryAttributeNames.IsCut, AttributeDomain.Primitive, totalFaces);
        var selection = target.Attributes.GetOrCreate<float>(GeometryAttributeNames.Selection, AttributeDomain.Primitive, totalFaces);
        Array.Copy(isCut, isCutAttribute.Values, totalFaces);
        Array.Copy(isCut, selection.Values, totalFaces);

        target.InvalidateTopologyCaches();
    }

    /// <summary>
    /// Surface points lie on the face they were cut from, so their values are the face corners' values weighted by
    /// mean value coordinates, which reduce to linear interpolation along edges and in triangles.
    /// </summary>
    private static void CarrySourceAttributes(Geometry source, Geometry target, CellResult[] cells)
    {
        var faceCount = target.PrimitiveCount;
        var faceSources = new int[faceCount];
        var faceBase = 0;
        foreach (var cell in cells)
        {
            Array.Copy(cell.FaceSources, 0, faceSources, faceBase, cell.FaceSources.Length);
            faceBase += cell.FaceSources.Length;
        }

        var pointFaces = new int[target.PointCount];
        Array.Fill(pointFaces, -1);
        var pointStencil = new GeometryAttributeStencil();
        var vertexStencil = new GeometryAttributeStencil();
        var primitiveStencil = new GeometryAttributeStencil();
        var weights = new List<float>();
        var offsets = target.PrimitiveVertexOffsets;
        for (var face = 0; face < faceCount; face++)
        {
            var sourceFace = faceSources[face];
            primitiveStencil.Begin();
            if (sourceFace >= 0)
                primitiveStencil.Push(sourceFace, 1);

            for (var corner = offsets[face]; corner < offsets[face + 1]; corner++)
            {
                var point = target.VertexPoints[corner];
                vertexStencil.Begin();
                if (sourceFace < 0)
                    continue;

                if (pointFaces[point] < 0)
                    pointFaces[point] = sourceFace;

                PushFaceWeights(source, sourceFace, target.Positions[point], weights, vertexStencil, toPoints: false);
            }
        }

        for (var point = 0; point < target.PointCount; point++)
        {
            pointStencil.Begin();
            if (pointFaces[point] >= 0)
                PushFaceWeights(source, pointFaces[point], target.Positions[point], weights, pointStencil, toPoints: true);
        }

        pointStencil.Apply(source.Attributes, target.Attributes, AttributeDomain.Point);
        vertexStencil.Apply(source.Attributes, target.Attributes, AttributeDomain.Vertex, WrittenVertexAttributes);
        primitiveStencil.Apply(source.Attributes, target.Attributes, AttributeDomain.Primitive, WrittenPrimitiveAttributes);
    }

    /** Pushes the mean value coordinates of a position over a source face's corners, as source vertices or their points. */
    private static void PushFaceWeights(Geometry source, int face, Vector3 position, List<float> weights, GeometryAttributeStencil stencil, bool toPoints)
    {
        var start = source.PrimitiveVertexOffsets[face];
        var count = source.PrimitiveVertexOffsets[face + 1] - start;
        GetMeanValueWeights(source, start, count, position, weights);
        for (var index = 0; index < count; index++)
        {
            if (weights[index] != 0)
                stencil.Push(toPoints ? source.VertexPoints[start + index] : start + index, weights[index]);
        }
    }

    private static void GetMeanValueWeights(Geometry source, int vertexStart, int count, Vector3 position, List<float> weights)
    {
        weights.Clear();
        for (var index = 0; index < count; index++)
            weights.Add(0);

        Vector3 Offset(int index) => source.Positions[source.VertexPoints[vertexStart + index]] - position;

        // On a corner or an edge the weights are linear there; elsewhere tan(half angle) at the position
        for (var index = 0; index < count; index++)
        {
            var a = Offset(index);
            var b = Offset((index + 1) % count);
            var lengthA = a.Length();
            var lengthB = b.Length();
            if (lengthA < 1e-9f)
            {
                weights[index] = 1;
                return;
            }

            var cross = Vector3.Cross(a, b).Length();
            if (cross <= 1e-6f * lengthA * lengthB && Vector3.Dot(a, b) < 0)
            {
                weights[index] = lengthB / (lengthA + lengthB);
                weights[(index + 1) % count] = lengthA / (lengthA + lengthB);
                return;
            }
        }

        var sum = 0f;
        for (var index = 0; index < count; index++)
        {
            var previous = Offset((index + count - 1) % count);
            var current = Offset(index);
            var next = Offset((index + 1) % count);
            var weight = (TanHalfAngle(previous, current) + TanHalfAngle(current, next)) / current.Length();
            weights[index] = weight;
            sum += weight;
        }

        if (MathF.Abs(sum) < 1e-12f)
            return;

        for (var index = 0; index < count; index++)
            weights[index] /= sum;
    }

    private static float TanHalfAngle(Vector3 a, Vector3 b)
    {
        var denominator = a.Length() * b.Length() + Vector3.Dot(a, b);
        return denominator > 1e-12f ? Vector3.Cross(a, b).Length() / denominator : 0;
    }

    /** Normals are rebuilt from the clipped corners, and the cut flags are the op's own. */
    private static readonly string[] WrittenVertexAttributes = [GeometryAttributeNames.Normal];

    private static readonly string[] WrittenPrimitiveAttributes = [GeometryAttributeNames.IsCut, GeometryAttributeNames.Selection];

    /// <summary>Output of one cell, in cell-local indices.</summary>
    /// <param name="FaceSources">Per face: the source face it was cut from, -1 for caps and hull faces.</param>
    private readonly record struct CellResult(Vector3[] Positions, int[] Corners, Vector3[] Normals, int[] FaceOffsets, bool[] IsCap, int[] FaceSources);

    /** A dropped chunk: no points, no faces, an empty face offset table. */
    private static readonly CellResult EmptyCell = new([], [], [], [0], [], []);

    /// <summary>
    /// Per-thread clipping state. Everything a cell needs lives here, so cells can be
    /// built concurrently without touching op-level buffers.
    /// </summary>
    private sealed class CellBuilder
    {
        public CellResult BuildCell(SourceIndex source, MeshInsideTester insideTester, Vector3[] seeds, int seedIndex, bool withNormals,
                                   bool sourceIsClosed,
                                    bool fillInterior)
        {
            var seed = seeds[seedIndex];
            // All tolerances scale with the mesh: welding, chaining and hull tests must agree,
            // otherwise a point can be "on the hull" for one step and a separate vertex for the next.
            _weldEpsilon = source.Extent * WeldToleranceFactor;
            _weldEpsilonSq = _weldEpsilon * _weldEpsilon;
            _weldGridScale = 1f / _weldEpsilon;
            // Plane tolerances stay at float-noise scale (welding is three orders coarser and
            // would reclassify real geometry), but they scale with the mesh so a large model
            // does not fall below them. The collector is the looser of the two so that a point
            // the clipper placed on the plane is still recognised as lying in it.
            _planeEpsilon = source.Extent * ClipToleranceFactor;
            _probeDepth = _weldEpsilon * 0.1f;
            _onPlaneEpsilon = source.Extent * OnPlaneToleranceFactor;

            // Nearest seeds first: once a bisector is farther than the cell's bounding
            // radius, no remaining plane can touch the cell.
            if (_order.Length < seeds.Length)
            {
                _order = new int[seeds.Length];
                _distances = new float[seeds.Length];
            }

            for (var i = 0; i < seeds.Length; i++)
            {
                _order[i] = i;
                _distances[i] = Vector3.DistanceSquared(seeds[i], seed);
            }

            Array.Sort(_distances, _order, 0, seeds.Length);

            // Pass 1: the cell as a convex hull, starting from the mesh bounding box (6 quads).
            // Cheap, and it yields the planes that matter plus a tight AABB for the cell.
            _polygonPool.ReturnAll(_polygons);
            source.AddBoundsBox(_polygons, _polygonPool);
            _planes.Clear();
            var boundingRadius = ComputeBoundingRadius(seed);
            for (var rank = 0; rank < seeds.Length && _polygons.Count > 0; rank++)
            {
                var otherIndex = _order[rank];
                if (otherIndex == seedIndex)
                    continue;

                var length = MathF.Sqrt(_distances[rank]);
                if (length < 1e-8f)
                    continue;

                if (length * 0.5f > boundingRadius)
                    break;

                var planeNormal = (seeds[otherIndex] - seed) / length;
                var planeOffset = Vector3.Dot(planeNormal, (seed + seeds[otherIndex]) * 0.5f);
                if (ClipByPlane(planeNormal, planeOffset))
                {
                    // A plane that doesn't touch the hull can't touch the mesh cell inside it.
                    // Its exact face keeps the hull closed (bounds and radius stay right).
                    _planes.Add((planeNormal, planeOffset));
                    var face = BuildHullFace(source, _planes.Count - 1);
                    if (face != null)
                        _polygons.Add(face);

                    boundingRadius = ComputeBoundingRadius(seed);
                }
            }

            ComputeBounds(out var cellMin, out var cellMax);

            // The hull faces on cell planes are the boundary the surface cuts get closed against
            _polygonPool.ReturnAll(_hull);
            for (var i = _polygons.Count - 1; i >= 0; i--)
            {
                var polygon = _polygons[i];
                if (polygon.PlaneIndex >= 0 && polygon.Vertices.Count >= 3)
                {
                    _hull.Add(polygon);
                    _polygons.RemoveAt(i);
                }
            }

            _polygonPool.ReturnAll(_polygons);

            // Pass 2: source polygons in the hull region. Fully inside -> kept by reference,
            // straddling -> cloned and clipped, outside -> dropped before any copy is made.
            _kept.Clear();
            source.CollectCandidates(cellMin, cellMax, _planes, _planeEpsilon, _kept, _polygons, _polygonPool, ref _stamp, ref _stamps);

            // Clip the surface by all planes first - caps are derived afterwards from the
            // final cut edges, so their construction doesn't depend on the plane order.
            for (var planeIndex = 0; planeIndex < _planes.Count; planeIndex++)
            {
                var (planeNormal, planeOffset) = _planes[planeIndex];
                ClipByPlane(planeNormal, planeOffset);
            }

            var surfaceCount = _polygons.Count;
            if (_planeCapped.Length < _planes.Count)
            {
                _planeCapped = new bool[_planes.Count];
                _planeCoplanar = new bool[_planes.Count];
            }

            Array.Clear(_planeCapped, 0, _planes.Count);
            Array.Clear(_planeCoplanar, 0, _planes.Count);

            // All cuts first: where a cut ends on the edge two planes share, both planes must
            // subdivide that edge at the same point, or their caps meet in a T-junction.
            while (_planeSegments.Count < _planes.Count)
                _planeSegments.Add([]);

            _cellEdgePoints.Clear();
            for (var planeIndex = 0; planeIndex < _planes.Count; planeIndex++)
            {
                var (planeNormal, planeOffset) = _planes[planeIndex];
                CollectPlaneSegments(planeNormal, planeOffset, surfaceCount);
                var stored = _planeSegments[planeIndex];
                stored.Clear();
                stored.AddRange(_cutSegments);
                foreach (var (from, to) in _cutSegments)
                {
                    AddCellEdgePoint(from.Position);
                    AddCellEdgePoint(to.Position);
                }

            }

            for (var planeIndex = 0; planeIndex < _planes.Count; planeIndex++)
            {
                var (planeNormal, planeOffset) = _planes[planeIndex];
                Polygon? hullFace = null;
                foreach (var candidate in _hull)
                {
                    if (candidate.PlaneIndex == planeIndex && candidate.Vertices.Count >= 3)
                    {
                        hullFace = candidate;
                        break;
                    }
                }

                _cutSegments.Clear();
                _cutSegments.AddRange(_planeSegments[planeIndex]);
                BuildCapsForPlane(planeNormal, planeOffset, planeIndex, hullFace, fillInterior, insideTester);
            }

            CloseFacesWithoutCuts(insideTester);
            _polygonPool.ReturnAll(_hull);

            // Emit with per-cell point dedup so each chunk is watertight
            _pointLookup.Clear();
            _nextInBucket.Clear();
            _positions.Clear();
            _corners.Clear();
            _normals.Clear();
            _faceOffsets.Clear();
            _isCap.Clear();
            _faceSources.Clear();
            _faceOffsets.Add(0);
            EmitPolygons(_kept, withNormals);
            EmitPolygons(_polygons, withNormals);
            RemoveDuplicateFaces();
            SplitOpenEdgesAtTJunctions();
            FillCapHoles(withNormals, sourceIsClosed);

            // A chunk with fewer than four points is a triangle or an edge, and a flat chunk has no
            // volume; neither can survive an export.
            if (_positions.Count < 4 || MathF.Abs(CellVolume()) <= 1e-12f)
                return EmptyCell;

            return new CellResult(_positions.ToArray(), _corners.ToArray(), _normals.ToArray(), _faceOffsets.ToArray(), _isCap.ToArray(), _faceSources.ToArray());
        }

        /// <summary>
        /// The cell's face on one plane: a rectangle spanning the mesh bounds, clipped by the
        /// bounding box and all other cell planes. Null if nothing remains.
        /// </summary>
        private Polygon? BuildHullFace(SourceIndex source, int planeIndex)
        {
            var (normal, offset) = _planes[planeIndex];
            var center = normal * offset;
            var tangent = Vector3.Normalize(Vector3.Cross(normal, MathF.Abs(normal.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX));
            var bitangent = Vector3.Cross(normal, tangent);
            var extent = Vector3.Distance(source.Min, source.Max) + Vector3.Distance(center, (source.Min + source.Max) * 0.5f);

            var face = _polygonPool.Rent();
            face.IsCap = true;
            face.PlaneIndex = planeIndex;
            face.Vertices.Add(new Vertex(center - tangent * extent - bitangent * extent, normal));
            face.Vertices.Add(new Vertex(center + tangent * extent - bitangent * extent, normal));
            face.Vertices.Add(new Vertex(center + tangent * extent + bitangent * extent, normal));
            face.Vertices.Add(new Vertex(center - tangent * extent + bitangent * extent, normal));
            if (Vector3.Dot(NewellNormal(face), normal) < 0)
                face.Vertices.Reverse();

            // Bounding box as six half-spaces, then the other planes
            var min = source.Min;
            var max = source.Max;
            var ok = ClipPolygon(face, -Vector3.UnitX, -min.X) && ClipPolygon(face, Vector3.UnitX, max.X)
                     && ClipPolygon(face, -Vector3.UnitY, -min.Y) && ClipPolygon(face, Vector3.UnitY, max.Y)
                     && ClipPolygon(face, -Vector3.UnitZ, -min.Z) && ClipPolygon(face, Vector3.UnitZ, max.Z);
            for (var other = 0; ok && other < _planes.Count; other++)
            {
                if (other == planeIndex)
                    continue;

                var (n, d) = _planes[other];
                ok = ClipPolygon(face, n, d);
            }

            if (ok && face.Vertices.Count >= 3)
                return face;

            _polygonPool.Return(face);
            return null;
        }

        /// <summary>Sutherland-Hodgman of a single polygon against dot(n, x) &lt;= offset. False if nothing remains.</summary>
        private bool ClipPolygon(Polygon polygon, Vector3 planeNormal, float planeOffset)
        {
            var vertices = polygon.Vertices;
            _clipScratch.Clear();
            for (var i = 0; i < vertices.Count; i++)
            {
                var current = vertices[i];
                var next = vertices[(i + 1) % vertices.Count];
                var currentDistance = Vector3.Dot(planeNormal, current.Position) - planeOffset;
                var nextDistance = Vector3.Dot(planeNormal, next.Position) - planeOffset;
                if (currentDistance <= _planeEpsilon)
                    _clipScratch.Add(current);

                if (StrictlyCrosses(currentDistance, nextDistance, _planeEpsilon))
                    _clipScratch.Add(Vertex.Lerp(current, next, CrossingFraction(currentDistance, nextDistance)));
            }

            vertices.Clear();
            vertices.AddRange(_clipScratch);
            return vertices.Count >= 3;
        }

        /// <summary>True only when the edge passes from one side of the plane to the other without
        /// either end lying within the tolerance of it.</summary>
        private static bool StrictlyCrosses(float currentDistance, float nextDistance, float epsilon)
        {
            return (currentDistance < -epsilon && nextDistance > epsilon)
                   || (currentDistance > epsilon && nextDistance < -epsilon);
        }

        private static float CrossingFraction(float currentDistance, float nextDistance)
        {
            return Math.Clamp(currentDistance / (currentDistance - nextDistance), 0f, 1f);
        }

        private static Vector3 Centroid(Polygon polygon)
        {
            var sum = Vector3.Zero;
            foreach (var vertex in polygon.Vertices)
            {
                sum += vertex.Position;
            }

            return sum / polygon.Vertices.Count;
        }

        private void EmitPolygons(List<Polygon> polygons, bool withNormals)
        {
            foreach (var polygon in polygons)
            {
                if (polygon.Vertices.Count < 3)
                    continue;

                // Welding can collapse neighbouring corners onto one point; a repeated corner
                // would leave a degenerate fan triangle (half the face missing), so skip it.
                var cornerStart = _corners.Count;
                foreach (var vertex in polygon.Vertices)
                {
                    var pointId = GetOrAddPoint(vertex.Position);
                    if (_corners.Count > cornerStart && _corners[^1] == pointId)
                        continue;

                    _corners.Add(pointId);
                    _normals.Add(withNormals ? vertex.Normal : Vector3.Zero);
                }

                while (_corners.Count - cornerStart > 1 && _corners[^1] == _corners[cornerStart])
                {
                    _corners.RemoveAt(_corners.Count - 1);
                    _normals.RemoveAt(_normals.Count - 1);
                }

                if (_corners.Count - cornerStart < 3)
                {
                    _corners.RemoveRange(cornerStart, _corners.Count - cornerStart);
                    _normals.RemoveRange(cornerStart, _normals.Count - cornerStart);
                    continue;
                }

                _faceOffsets.Add(_corners.Count);
                _isCap.Add(polygon.IsCap);
                _faceSources.Add(polygon.IsCap ? -1 : polygon.SourceFace);
            }
        }

        /// <summary>
        /// Two caps on one plane can end up with the same corners (a chain that failed to
        /// link and walked the hull on its own). A second face over the same corners is never
        /// legitimate in a cell, so it is dropped here.
        /// </summary>
        private void RemoveDuplicateFaces()
        {
            var faceCount = _faceOffsets.Count - 1;
            _faceKeys.Clear();
            _keepFace.Clear();
            var anyDuplicate = false;
            for (var f = 0; f < faceCount; f++)
            {
                var start = _faceOffsets[f];
                var end = _faceOffsets[f + 1];
                var key = 0L;
                var sum = 0L;
                for (var c = start; c < end; c++)
                {
                    var id = _corners[c];
                    key ^= (id + 1L) * unchecked((long)0x9E3779B97F4A7C15UL); // order-independent
                    sum += id;
                }

                key ^= sum << 20;
                key ^= (long)(end - start) << 56;
                var keep = _faceKeys.Add(key);
                _keepFace.Add(keep);
                anyDuplicate |= !keep;
            }

            if (!anyDuplicate)
                return;

            var writeCorner = 0;
            var writeFace = 0;
            for (var f = 0; f < faceCount; f++)
            {
                var start = _faceOffsets[f];
                var end = _faceOffsets[f + 1];
                if (!_keepFace[f])
                    continue;

                for (var c = start; c < end; c++)
                {
                    _corners[writeCorner] = _corners[c];
                    _normals[writeCorner] = _normals[c];
                    writeCorner++;
                }

                _isCap[writeFace] = _isCap[f];
                _faceSources[writeFace] = _faceSources[f];
                _faceOffsets[writeFace + 1] = writeCorner;
                writeFace++;
            }

            _corners.RemoveRange(writeCorner, _corners.Count - writeCorner);
            _normals.RemoveRange(writeCorner, _normals.Count - writeCorner);
            _faceOffsets.RemoveRange(writeFace + 1, _faceOffsets.Count - writeFace - 1);
            _isCap.RemoveRange(writeFace, _isCap.Count - writeFace);
            _faceSources.RemoveRange(writeFace, _faceSources.Count - writeFace);
        }

        /// <summary>
        /// Splits open edges at the open-edge points lying on them. A cap's outline can run straight past a point where
        /// the face across the edge is split (two collinear cuts, a source edge ending on the cut line), and the two
        /// faces then meet in a T-junction: closed in space, but every edge along it stays open.
        /// </summary>
        private void SplitOpenEdgesAtTJunctions()
        {
            var faceCount = _faceOffsets.Count - 1;
            _directedEdges.Clear();
            for (var f = 0; f < faceCount; f++)
            {
                var start = _faceOffsets[f];
                var end = _faceOffsets[f + 1];
                for (var c = start; c < end; c++)
                {
                    _directedEdges.Add((_corners[c], _corners[c + 1 == end ? start : c + 1]));
                }
            }

            _openEdgePoints.Clear();
            foreach (var (a, b) in _directedEdges)
            {
                if (_directedEdges.Contains((b, a)))
                    continue;

                _openEdgePoints.Add(a);
                _openEdgePoints.Add(b);
            }

            if (_openEdgePoints.Count == 0)
                return;

            _splitCorners.Clear();
            _splitNormals.Clear();
            _splitFaceOffsets.Clear();
            _splitFaceOffsets.Add(0);
            var anySplit = false;
            var writeFace = 0;
            for (var f = 0; f < faceCount; f++)
            {
                var start = _faceOffsets[f];
                var end = _faceOffsets[f + 1];
                var splitStart = _splitCorners.Count;
                for (var c = start; c < end; c++)
                {
                    var next = c + 1 == end ? start : c + 1;
                    var a = _corners[c];
                    var b = _corners[next];
                    _splitCorners.Add(a);
                    _splitNormals.Add(_normals[c]);
                    if (_directedEdges.Contains((b, a)))
                        continue;

                    var pa = _positions[a];
                    var ab = _positions[b] - pa;
                    var lengthSq = ab.LengthSquared();
                    if (lengthSq < _weldEpsilonSq)
                        continue;

                    _pointsOnOpenEdge.Clear();
                    foreach (var point in _openEdgePoints)
                    {
                        if (point == a || point == b)
                            continue;

                        var t = Vector3.Dot(_positions[point] - pa, ab) / lengthSq;
                        if (t <= 0 || t >= 1)
                            continue;

                        if (Vector3.DistanceSquared(_positions[point], pa + ab * t) < _weldEpsilonSq)
                            _pointsOnOpenEdge.Add((t, point));
                    }

                    if (_pointsOnOpenEdge.Count == 0)
                        continue;

                    anySplit = true;
                    _pointsOnOpenEdge.Sort((x, y) => x.T.CompareTo(y.T));
                    foreach (var (t, point) in _pointsOnOpenEdge)
                    {
                        var normal = Vector3.Lerp(_normals[c], _normals[next], t);
                        _splitCorners.Add(point);
                        _splitNormals.Add(normal.LengthSquared() > 1e-10f ? Vector3.Normalize(normal) : normal);
                    }
                }

                RemoveSplitSpikes(splitStart);
                if (_splitCorners.Count - splitStart < 3)
                {
                    _splitCorners.RemoveRange(splitStart, _splitCorners.Count - splitStart);
                    _splitNormals.RemoveRange(splitStart, _splitNormals.Count - splitStart);
                    continue;
                }

                _isCap[writeFace] = _isCap[f];
                _faceSources[writeFace] = _faceSources[f];
                writeFace++;
                _splitFaceOffsets.Add(_splitCorners.Count);
            }

            if (!anySplit)
                return;

            _isCap.RemoveRange(writeFace, _isCap.Count - writeFace);
            _faceSources.RemoveRange(writeFace, _faceSources.Count - writeFace);

            _corners.Clear();
            _corners.AddRange(_splitCorners);
            _normals.Clear();
            _normals.AddRange(_splitNormals);
            _faceOffsets.Clear();
            _faceOffsets.AddRange(_splitFaceOffsets);
        }

        /// <summary>
        /// Splitting a sliver can put a corner on its own opposite edge, which folds the outline back on itself
        /// (a, b, a). The spike has no area; dropped, a sliver shrinks below three corners and is removed.
        /// </summary>
        private void RemoveSplitSpikes(int cornerStart)
        {
            var index = 0;
            while (_splitCorners.Count - cornerStart >= 3 && index < _splitCorners.Count - cornerStart)
            {
                var count = _splitCorners.Count - cornerStart;
                var previous = cornerStart + (index + count - 1) % count;
                var next = cornerStart + (index + 1) % count;
                if (_splitCorners[previous] != _splitCorners[next])
                {
                    index++;
                    continue;
                }

                // The tip and the corner repeating the base; the higher position goes first
                var tip = cornerStart + index;
                var first = Math.Max(tip, next);
                var second = Math.Min(tip, next);
                _splitCorners.RemoveAt(first);
                _splitNormals.RemoveAt(first);
                _splitCorners.RemoveAt(second);
                _splitNormals.RemoveAt(second);
                index = 0;
            }
        }

        /// <summary>
        /// Closes the holes left between caps: a boundary loop whose edges all belong to cap
        /// faces is a missing piece of cut surface (a sliver where several planes nearly meet,
        /// or a cap whose chain was too degenerate to build). Loops that touch surface edges
        /// are the real boundary of an open input mesh and stay open - unless every edge is
        /// tiny, which is a degenerate corner at the surface, not a mesh border.
        /// </summary>
        private void FillCapHoles(bool withNormals, bool sourceIsClosed)
        {
            var faceCount = _faceOffsets.Count - 1;
            _edgeUse.Clear();
            for (var f = 0; f < faceCount; f++)
            {
                var start = _faceOffsets[f];
                var end = _faceOffsets[f + 1];
                for (var c = start; c < end; c++)
                {
                    var a = _corners[c];
                    var b = _corners[c + 1 == end ? start : c + 1];
                    var key = a < b ? (a, b) : (b, a);
                    _edgeUse[key] = _edgeUse.GetValueOrDefault(key) + 1;
                }
            }

            // Boundary edges as undirected pairs. The directed walk below cannot close a pinched
            // boundary whose two branches leave the same point; the undirected fallback can.
            _unfilledEdges.Clear();
            _boundaryAdjacency.Clear();
            _boundaryFaceOfEdge.Clear();
            // Directed: the hole runs opposite to the face edge, so it inherits a consistent winding
            _holeEdges.Clear();
            _surfaceHoleEdges.Clear();
            for (var f = 0; f < faceCount; f++)
            {
                var start = _faceOffsets[f];
                var end = _faceOffsets[f + 1];
                for (var c = start; c < end; c++)
                {
                    var a = _corners[c];
                    var b = _corners[c + 1 == end ? start : c + 1];
                    var key = a < b ? (a, b) : (b, a);
                    if (_edgeUse[key] != 1)
                        continue;

                    _holeEdges[b] = a;
                    if (!_isCap[f])
                        _surfaceHoleEdges.Add(b);

                    _unfilledEdges.Add(key);
                    _boundaryFaceOfEdge[key] = f;
                    if (!_boundaryAdjacency.TryGetValue(a, out var neighboursA))
                    {
                        neighboursA = [];
                        _boundaryAdjacency[a] = neighboursA;
                    }
                    neighboursA.Add((b, key));
                    if (!_boundaryAdjacency.TryGetValue(b, out var neighboursB))
                    {
                        neighboursB = [];
                        _boundaryAdjacency[b] = neighboursB;
                    }
                    neighboursB.Add((a, key));
                }
            }

            if (_holeEdges.Count == 0)
                return;

            _holeUsed.Clear();
            foreach (var loopStart in _holeEdges.Keys)
            {
                if (_holeUsed.Contains(loopStart))
                    continue;

                _holeLoop.Clear();
                var current = loopStart;
                var closed = false;
                for (var guard = 0; guard <= _holeEdges.Count; guard++)
                {
                    _holeLoop.Add(current);
                    _holeUsed.Add(current);
                    if (!_holeEdges.TryGetValue(current, out var next))
                        break; // continues on a surface edge: not a cap hole

                    if (next == loopStart)
                    {
                        closed = true;
                        break;
                    }

                    if (_holeUsed.Contains(next))
                        break;

                    current = next;
                }

                if (!closed || _holeLoop.Count < 3)
                    continue;

                var usesSurfaceEdge = false;
                var isTiny = true;
                var tinyLimitSq = _weldEpsilonSq * 64;
                for (var i = 0; i < _holeLoop.Count; i++)
                {
                    usesSurfaceEdge |= _surfaceHoleEdges.Contains(_holeLoop[i]);
                    var p0 = _positions[_holeLoop[i]];
                    var p1 = _positions[_holeLoop[(i + 1) % _holeLoop.Count]];
                    isTiny &= Vector3.DistanceSquared(p0, p1) < tinyLimitSq;
                }

                // A loop running along surface edges is normally left alone: it may be a hole the
                // input already had, and a flat patch there would invent surface. Out of a closed
                // solid there is no such hole, so the gap is ours to close.
                if (usesSurfaceEdge && !isTiny && !sourceIsClosed)
                    continue;


                AddHolePatch(_holeLoop, withNormals);
                for (var i = 0; i < _holeLoop.Count; i++)
                {
                    var a = _holeLoop[i];
                    var b = _holeLoop[(i + 1) % _holeLoop.Count];
                    _unfilledEdges.Remove(a < b ? (a, b) : (b, a));
                }
            }

            // A boundary can be pinched: two boundary edges leave the same point, so the directed
            // walk above never closes it and a sliver stays open. Find the cycle as undirected
            // edges and patch it. This is mainly a degenerate corner where a cell plane grazes a
            // surface vertex; out of a closed input any leftover boundary is ours to close.
            while (_unfilledEdges.Count > 0)
            {
                var startEdge = default((int, int));
                foreach (var edge in _unfilledEdges)
                {
                    startEdge = edge;
                    break;
                }

                _fallbackLoop.Clear();
                _fallbackLoop.Add(startEdge.Item1);
                _fallbackLoop.Add(startEdge.Item2);
                _fallbackUsedEdges.Clear();
                _fallbackUsedEdges.Add(startEdge);
                if (TryFindUndirectedBoundaryCycle(startEdge.Item1, startEdge.Item2)
                    && _fallbackLoop.Count >= 3
                    && ShouldPatchHole(_fallbackLoop, sourceIsClosed))
                {
                    OrientHolePatch(_fallbackLoop);
                    AddHolePatch(_fallbackLoop, withNormals);
                    foreach (var edge in _fallbackUsedEdges)
                        _unfilledEdges.Remove(edge);
                }
                else
                {
                    _unfilledEdges.Remove(startEdge);
                }
            }
        }

        /** Depth-first search for a cycle of unfilled boundary edges from <paramref name="current"/> back to <paramref name="start"/>. */
        private bool TryFindUndirectedBoundaryCycle(int start, int current)
        {
            if (!_boundaryAdjacency.TryGetValue(current, out var neighbours))
                return false;

            foreach (var (other, key) in neighbours)
            {
                if (!_unfilledEdges.Contains(key) || !_fallbackUsedEdges.Add(key))
                    continue;

                if (other == start)
                    return true;

                if (_fallbackLoop.Contains(other))
                {
                    _fallbackUsedEdges.Remove(key);
                    continue;
                }

                _fallbackLoop.Add(other);
                if (TryFindUndirectedBoundaryCycle(start, other))
                    return true;

                _fallbackLoop.RemoveAt(_fallbackLoop.Count - 1);
                _fallbackUsedEdges.Remove(key);
            }

            return false;
        }

        /** Same rule as the directed pass: leave a real surface border of an open input alone. */
        private bool ShouldPatchHole(List<int> loop, bool sourceIsClosed)
        {
            var usesSurfaceEdge = false;
            var isTiny = true;
            var tinyLimitSq = _weldEpsilonSq * 64;
            for (var i = 0; i < loop.Count; i++)
            {
                var point = loop[i];
                var next = loop[(i + 1) % loop.Count];
                usesSurfaceEdge |= _surfaceHoleEdges.Contains(next);
                isTiny &= Vector3.DistanceSquared(_positions[point], _positions[next]) < tinyLimitSq;
            }

            return !usesSurfaceEdge || isTiny || sourceIsClosed;
        }

        /**
         * Winds the fallback loop like the face it continues. The patch is usually the missing piece of a cap,
         * so the face to match is the most coplanar neighbour - not the first boundary face, which may be a wall
         * perpendicular to the patch and would flip it the wrong way, leaving a coplanar but inward-facing sliver.
         */
        private void OrientHolePatch(List<int> loop)
        {
            var normal = HoleNormal(loop);
            if (normal.LengthSquared() < 1e-20f)
                return;

            var bestParallel = 0.5f;
            var flip = false;
            for (var i = 0; i < loop.Count; i++)
            {
                var a = loop[i];
                var b = loop[(i + 1) % loop.Count];
                if (!_boundaryFaceOfEdge.TryGetValue(a < b ? (a, b) : (b, a), out var face))
                    continue;

                var dot = Vector3.Dot(normal, FaceNormal(face));
                var parallel = MathF.Abs(dot);
                if (parallel <= bestParallel)
                    continue;

                bestParallel = parallel;
                flip = dot < 0;
            }

            if (flip)
                loop.Reverse();
        }

        private Vector3 HoleNormal(List<int> loop)
        {
            var normal = Vector3.Zero;
            for (var i = 0; i < loop.Count; i++)
            {
                var p0 = _positions[loop[i]];
                var p1 = _positions[loop[(i + 1) % loop.Count]];
                normal += new Vector3((p0.Y - p1.Y) * (p0.Z + p1.Z),
                                      (p0.Z - p1.Z) * (p0.X + p1.X),
                                      (p0.X - p1.X) * (p0.Y + p1.Y));
            }

            return normal.LengthSquared() > 1e-20f ? Vector3.Normalize(normal) : normal;
        }

        private Vector3 FaceNormal(int face)
        {
            var start = _faceOffsets[face];
            var end = _faceOffsets[face + 1];
            var normal = Vector3.Zero;
            for (var c = start; c < end; c++)
            {
                var p0 = _positions[_corners[c]];
                var p1 = _positions[_corners[c + 1 == end ? start : c + 1]];
                normal += new Vector3((p0.Y - p1.Y) * (p0.Z + p1.Z),
                                      (p0.Z - p1.Z) * (p0.X + p1.X),
                                      (p0.X - p1.X) * (p0.Y + p1.Y));
            }

            return normal.LengthSquared() > 1e-20f ? Vector3.Normalize(normal) : normal;
        }

        private void AddHolePatch(List<int> loop, bool withNormals)
        {
            var normal = HoleNormal(loop);

            // A loop around a corner between a cap and the surface is not planar. One N-gon would
            // fold over the neighbouring faces, a fan would invent a lid, and dropping the whole
            // chunk would lose a real part. Leave that corner open instead.
            if (loop.Count > 3 && !IsPlanar(loop, normal))
                return;

            foreach (var pointId in loop)
            {
                _corners.Add(pointId);
                _normals.Add(withNormals ? normal : Vector3.Zero);
            }

            _faceOffsets.Add(_corners.Count);
            _isCap.Add(true);
            _faceSources.Add(-1);
        }

        /** True when the loop is flat enough to be one N-gon. */
        private bool IsPlanar(List<int> loop, Vector3 normal)
        {
            var centre = Vector3.Zero;
            foreach (var point in loop)
                centre += _positions[point];

            centre /= loop.Count;
            var limit = _weldEpsilon * 2;
            foreach (var point in loop)
            {
                if (MathF.Abs(Vector3.Dot(normal, _positions[point] - centre)) > limit)
                    return false;
            }

            return true;
        }

        /** Signed volume of the cell built so far; a flat or point-like chunk has none. */
        private float CellVolume()
        {
            var sum = 0.0;
            var faceCount = _faceOffsets.Count - 1;
            for (var face = 0; face < faceCount; face++)
            {
                var start = _faceOffsets[face];
                var end = _faceOffsets[face + 1];
                if (end - start < 3)
                    continue;

                var p0 = _positions[_corners[start]];
                for (var c = start + 2; c < end; c++)
                {
                    sum += Vector3.Dot(p0, Vector3.Cross(_positions[_corners[c - 1]], _positions[_corners[c]])) / 6.0;
                }
            }

            return (float)sum;
        }

        private void ComputeBounds(out Vector3 min, out Vector3 max)
        {
            min = new Vector3(float.MaxValue);
            max = new Vector3(float.MinValue);
            foreach (var polygon in _polygons)
            {
                foreach (var vertex in polygon.Vertices)
                {
                    min = Vector3.Min(min, vertex.Position);
                    max = Vector3.Max(max, vertex.Position);
                }
            }
        }

        private float ComputeBoundingRadius(Vector3 seed)
        {
            var maxSq = 0f;
            foreach (var polygon in _polygons)
            {
                foreach (var vertex in polygon.Vertices)
                {
                    var d = Vector3.DistanceSquared(vertex.Position, seed);
                    if (d > maxSq)
                        maxSq = d;
                }
            }

            return MathF.Sqrt(maxSq);
        }

        /// <summary>
        /// Clips every polygon in _polygons to the half-space dot(n, x) &lt;= offset. Returns
        /// whether anything changed. Caps are not built here - they're derived afterwards
        /// from the final cut edges (see BuildCapsForPlane).
        /// </summary>
        private bool ClipByPlane(Vector3 planeNormal, float planeOffset)
        {
            _cutSegments.Clear();
            var anyClipped = false;

            for (var polygonIndex = _polygons.Count - 1; polygonIndex >= 0; polygonIndex--)
            {
                var polygon = _polygons[polygonIndex];
                var vertices = polygon.Vertices;
                var allInside = true;
                var allOutside = true;
                foreach (var vertex in vertices)
                {
                    if (Vector3.Dot(planeNormal, vertex.Position) - planeOffset > _planeEpsilon)
                        allInside = false;
                    else
                        allOutside = false;
                }

                if (allInside)
                    continue;

                anyClipped = true;
                if (allOutside)
                {
                    _polygonPool.Return(polygon);
                    _polygons.RemoveAt(polygonIndex);
                    continue;
                }

                _clipScratch.Clear();
                Vertex? firstCut = null;
                var hasPendingEntry = false;
                var pendingEntry = default(Vertex);
                for (var i = 0; i < vertices.Count; i++)
                {
                    var current = vertices[i];
                    var next = vertices[(i + 1) % vertices.Count];
                    var currentDistance = Vector3.Dot(planeNormal, current.Position) - planeOffset;
                    var nextDistance = Vector3.Dot(planeNormal, next.Position) - planeOffset;
                    var currentInside = currentDistance <= _planeEpsilon;

                    if (currentInside)
                        _clipScratch.Add(current);

                    // A vertex on the plane is the crossing point itself; adding a lerped one
                    // beside it is what used to leave slivers, and with both distances inside
                    // the epsilon the fraction could even fall outside the edge entirely.
                    if (!StrictlyCrosses(currentDistance, nextDistance, _planeEpsilon))
                        continue;

                    var cut = Vertex.Lerp(current, next, CrossingFraction(currentDistance, nextDistance));
                    _clipScratch.Add(cut);
                    if (currentInside)
                    {
                        firstCut = cut; // leaving the kept side: segment starts here
                    }
                    else if (firstCut.HasValue)
                    {
                        _cutSegments.Add((firstCut.Value, cut));
                        firstCut = null;
                    }
                    else
                    {
                        firstCut = cut; // loop started outside; pair up at the wrap-around exit
                        pendingEntry = cut;
                        hasPendingEntry = true;
                    }
                }

                // A polygon that started outside pairs its first entry with the last exit
                if (hasPendingEntry && firstCut.HasValue && !firstCut.Value.Equals(pendingEntry))
                    _cutSegments.Add((firstCut.Value, pendingEntry));

                if (_clipScratch.Count < 3)
                {
                    _polygonPool.Return(polygon);
                    _polygons.RemoveAt(polygonIndex);
                }
                else
                {
                    vertices.Clear();
                    vertices.AddRange(_clipScratch);
                }
            }

            return anyClipped;
        }

        /// <summary>
        /// Gathers the edges of the surface polygons that lie in the plane, reversed so they
        /// run in the cap's winding, into _cutSegments. An edge shared by two surface
        /// polygons (the plane runs exactly along a mesh edge) is interior to the surface,
        /// not a cut boundary, so such pairs cancel out - otherwise both sides would grow
        /// their own chain and the plane would get two identical caps.
        /// </summary>
        private void CollectPlaneSegments(Vector3 planeNormal, float planeOffset, int surfaceCount)
        {
            _cutSegments.Clear();
            for (var polygonIndex = 0; polygonIndex < surfaceCount; polygonIndex++)
            {
                CollectPlaneSegments(_polygons[polygonIndex], planeNormal, planeOffset);
            }

            // Fully kept polygons can still have an edge on the plane; they are the "other side" of such an edge
            foreach (var polygon in _kept)
            {
                CollectPlaneSegments(polygon, planeNormal, planeOffset);
            }

            // Both copies of a shared edge come from the same source vertices, so they match to float noise. The
            // weld tolerance would also pair two consecutive short cuts (x to y, y to z with x near z) and delete
            // both, leaving a gap in the outline through which inside and outside regions merge.
            var matchSq = _onPlaneEpsilon * _onPlaneEpsilon;
            for (var i = _cutSegments.Count - 1; i >= 0; i--)
            {
                var (from, to) = _cutSegments[i];
                for (var j = i - 1; j >= 0; j--)
                {
                    var (otherFrom, otherTo) = _cutSegments[j];
                    var same = Vector3.DistanceSquared(from.Position, otherFrom.Position) < matchSq
                               && Vector3.DistanceSquared(to.Position, otherTo.Position) < matchSq;
                    var reversed = Vector3.DistanceSquared(from.Position, otherTo.Position) < matchSq
                                   && Vector3.DistanceSquared(to.Position, otherFrom.Position) < matchSq;
                    if (!same && !reversed)
                        continue;

                    _cutSegments.RemoveAt(i);
                    _cutSegments.RemoveAt(j);
                    i--;
                    break;
                }
            }
        }

        private void CollectPlaneSegments(Polygon polygon, Vector3 planeNormal, float planeOffset)
        {
            var vertices = polygon.Vertices;
            var count = vertices.Count;
            for (var i = 0; i < count; i++)
            {
                var a = vertices[i];
                var b = vertices[(i + 1) % count];
                if (MathF.Abs(Vector3.Dot(planeNormal, a.Position) - planeOffset) > _onPlaneEpsilon
                    || MathF.Abs(Vector3.Dot(planeNormal, b.Position) - planeOffset) > _onPlaneEpsilon)
                    continue;

                if (Vector3.DistanceSquared(a.Position, b.Position) < DegenerateEpsilonSq)
                    continue;

                _cutSegments.Add((b, a));
            }
        }

        /// <summary>
        /// Builds the cap(s) of one plane: the part of the cell's face on that plane that lies
        /// inside the solid. The face is triangulated with a constrained Delaunay triangulation:
        /// the hull loop bounds it and every cut segment is a constraint, so the edges of the
        /// triangulation separate exactly the regions the solid's surface cuts the face into.
        /// Each region is kept or dropped by probing the solid just inside the cell at its
        /// centroid. No chaining, no walking the hull, no assumption about the winding of the
        /// cuts: a concave cross section that meets the hull in several places yields several
        /// regions, and a region enclosed by a cut loop is a separate region too.
        /// </summary>
        private void BuildCapsForPlane(Vector3 planeNormal, float planeOffset, int planeIndex, Polygon? hullFace,
                                       bool fillInterior, MeshInsideTester insideTester)
        {
            if (hullFace == null || hullFace.Vertices.Count < 3)
                return;

            // A face no surface crosses is solid through or empty; the interior fill decides
            // whether cells lying entirely inside the solid are wanted at all.
            if (_cutSegments.Count == 0 && !fillInterior)
                return;

            _hullLoop.Clear();
            foreach (var vertex in hullFace.Vertices)
            {
                _hullLoop.Add(vertex.Position);
            }

            if (Vector3.Dot(NewellNormal(_hullLoop), planeNormal) < 0)
                _hullLoop.Reverse();

            // Surface polygons lying in the plane close the cell there themselves. The segment
            // collector cancels their outline (a neighbour shares every edge, both on the plane),
            // so those outlines are added as constraints here, and the regions they cover are
            // recognised and skipped below.
            _coplanar.Clear();
            foreach (var polygon in _polygons)
            {
                if (!polygon.IsCap && LiesInPlane(polygon, planeNormal, planeOffset))
                    _coplanar.Add(polygon);
            }

            foreach (var polygon in _kept)
            {
                if (LiesInPlane(polygon, planeNormal, planeOffset))
                    _coplanar.Add(polygon);
            }

            _planeCoplanar[planeIndex] = _coplanar.Count > 0;

            PlaneBasis(planeNormal, out var u, out var v);
            _capU = u;
            _capV = v;
            _capVertices.Clear();
            _capDelaunayVertices.Clear();
            _capBuckets.Clear();
            _capConstraints.Clear();
            _capConstraintKeys.Clear();

            // The cell face in plane coordinates: it is convex, so a cut segment can be clipped
            // against it exactly. A cut that ends a hair *inside* the face would otherwise be a
            // spur that does not split the region, and the whole face would be capped.
            _hull2D.Clear();
            var doubleArea = 0f;
            for (var i = 0; i < _hullLoop.Count; i++)
            {
                var a = _hullLoop[i];
                var b = _hullLoop[(i + 1) % _hullLoop.Count];
                _hull2D.Add(new Vector2(Vector3.Dot(a, u), Vector3.Dot(a, v)));
                doubleArea += Vector3.Dot(a, u) * Vector3.Dot(b, v) - Vector3.Dot(b, u) * Vector3.Dot(a, v);
            }

            _hullCcw = doubleArea > 0f;
            _capCuts.Clear();
            foreach (var (from, to) in _cutSegments)
            {
                var a2 = new Vector2(Vector3.Dot(from.Position, u), Vector3.Dot(from.Position, v));
                var b2 = new Vector2(Vector3.Dot(to.Position, u), Vector3.Dot(to.Position, v));
                if (!TryClipSegmentToHull(a2, b2, out var clippedA, out var clippedB))
                    continue;

                // A cut that stops a hair short of the face border would be a spur that does not
                // split the region; snap such ends onto the border so the constraint divides it.
                SnapToHull(ref clippedA);
                SnapToHull(ref clippedB);
                _capCuts.Add((ToPlanePoint(clippedA, planeNormal, planeOffset), ToPlanePoint(clippedB, planeNormal, planeOffset)));
                // Let the contour split its edge at these points too, so the cut constraint meets it.
                AddCellEdgePoint(ToPlanePoint(clippedA, planeNormal, planeOffset));
                AddCellEdgePoint(ToPlanePoint(clippedB, planeNormal, planeOffset));
            }

            // Every cut endpoint of any plane that lies on one of this face's edges becomes a
            // contour vertex, so neighbouring faces split their common edge the same way
            _hullIds.Clear();
            for (var i = 0; i < _hullLoop.Count; i++)
            {
                var a = _hullLoop[i];
                var b = _hullLoop[(i + 1) % _hullLoop.Count];
                _hullIds.Add(AddCapVertex(a));
                var ab = b - a;
                var lengthSq = ab.LengthSquared();
                if (lengthSq < _weldEpsilonSq)
                    continue;

                // Inserted exactly on the edge line: a point a hair off it (a source vertex the
                // neighbouring plane's cut ends at) would bend the contour into a needle region.
                // Cut endpoints near a hull edge get the same projection below, so they agree.
                _edgePoints.Clear();
                AddEdgeCandidates(a, b, ab, lengthSq, _cellEdgePoints);
                // The clipped cut ends have to be contour vertices too: otherwise the cut keeps a
                // dangling end on the edge and does not split the region.
                foreach (var (from, to) in _capCuts)
                {
                    AddEdgeCandidates(a, b, ab, lengthSq, [from, to]);
                }

                _edgePoints.Sort((x, y) => x.T.CompareTo(y.T));
                foreach (var (_, point) in _edgePoints)
                {
                    _hullIds.Add(AddCapVertex(point));
                }
            }


            if (_hullIds.Count < 3)
                return;

            for (var i = 0; i < _hullIds.Count; i++)
            {
                AddCapConstraint(_hullIds[i], _hullIds[(i + 1) % _hullIds.Count]);
            }

            // Cuts and coplanar outlines as constraint edges; a region boundary is then exactly
            // an edge of the triangulation and needs no offset or tolerance test.
            foreach (var (from, to) in _capCuts)
            {
                AddCapConstraint(AddCapVertex(from), AddCapVertex(to));
            }

            foreach (var polygon in _coplanar)
            {
                var outline = polygon.Vertices;
                for (var i = 0; i < outline.Count; i++)
                {
                    var a = outline[i].Position;
                    var b = outline[(i + 1) % outline.Count].Position;
                    var a2 = new Vector2(Vector3.Dot(a, u), Vector3.Dot(a, v));
                    var b2 = new Vector2(Vector3.Dot(b, u), Vector3.Dot(b, v));
                    if (!TryClipSegmentToHull(a2, b2, out var clippedA, out var clippedB))
                        continue;

                    AddCapConstraint(AddCapVertex(ToPlanePoint(clippedA, planeNormal, planeOffset)),
                                     AddCapVertex(ToPlanePoint(clippedB, planeNormal, planeOffset)));
                }
            }

            _capTriangles.Clear();
            Triangulation<double> triangulation;
            try
            {
                triangulation = new Triangulation<double>();
                triangulation.InsertVertices(_capDelaunayVertices);
                triangulation.InsertEdges(_capConstraints);
            }
            catch (Exception)
            {
                // Cut chains can cross the hull edge or another chain where a cell plane grazes a
                // corner. A conforming triangulation resolves that by splitting the constraints;
                // the added points are ordinary cap vertices on the same plane.
                try
                {
                    triangulation = new Triangulation<double>();
                    triangulation.InsertVertices(_capDelaunayVertices);
                    triangulation.ConformToEdges(_capConstraints);
                }
                catch (Exception)
                {
                    // Still degenerate: leave the face open. CloseFacesWithoutCuts won't fill it,
                    // because the plane has cuts and its inside has to come from the regions.
                    return;
                }
            }

            try
            {
                // The hull loop is the outer boundary. A closed cut loop is a region boundary, not a
                // hole: the region inside it is a cap face of the solid's cross-section.
                triangulation.EraseOuterTriangles();
            }
            catch (Exception)
            {
                return;
            }

            // The triangulation may have added intersection points, and it stores the constraints it
            // actually used (split into pieces). Take both back so the regions are separated exactly.
            _capVertices.Clear();
            foreach (var vertex in triangulation.Vertices.Span)
            {
                _capVertices.Add(_capU * (float)vertex.X + _capV * (float)vertex.Y + planeNormal * planeOffset);
            }

            _capConstraintKeys.Clear();
            foreach (var edge in triangulation.FixedEdges)
            {
                _capConstraintKeys.Add(PackEdge(edge.V1, edge.V2));
            }

            foreach (var triangle in triangulation.Triangles.Span)
            {
                if (triangle.V0 < 0 || triangle.V1 < 0 || triangle.V2 < 0
                    || triangle.V0 >= _capVertices.Count || triangle.V1 >= _capVertices.Count || triangle.V2 >= _capVertices.Count)
                    continue;

                _capTriangles.Add(triangle.V0);
                _capTriangles.Add(triangle.V1);
                _capTriangles.Add(triangle.V2);
            }

            var triangleCount = _capTriangles.Count / 3;
            if (triangleCount == 0)
                return;

            // Triangles that touch across an edge that is not a constraint belong to the same
            // region and share one verdict.
            _regionOf.Clear();
            _regionArea.Clear();
            _regionBest.Clear();
            _regionBestPerimeter.Clear();
            for (var t = 0; t < triangleCount; t++)
            {
                _regionOf.Add(t);
                _regionArea.Add(0f);
                _regionBest.Add(Vector3.Zero);
                _regionBestPerimeter.Add(0f);
            }

            _edgeOwner.Clear();
            for (var t = 0; t < triangleCount; t++)
            {
                for (var k = 0; k < 3; k++)
                {
                    var a = _capTriangles[t * 3 + k];
                    var b = _capTriangles[t * 3 + (k + 1) % 3];
                    if (_capConstraintKeys.Contains(PackEdge(a, b)))
                        continue;

                    var key = a < b ? (a, b) : (b, a);
                    if (!_edgeOwner.TryGetValue(key, out var other))
                    {
                        _edgeOwner[key] = t;
                        continue;
                    }

                    Union(t, other);
                }
            }

            for (var t = 0; t < triangleCount; t++)
            {
                if (!TryGetCapTriangle(t, out var p0, out var p1, out var p2))
                    continue;

                var area = Vector3.Cross(p1 - p0, p2 - p0).Length();
                var region = Find(t);
                if (area > _regionArea[region])
                {
                    _regionArea[region] = area;
                    _regionBest[region] = (p0 + p1 + p2) / 3f;
                    _regionBestPerimeter[region] = Vector3.Distance(p0, p1) + Vector3.Distance(p1, p2) + Vector3.Distance(p2, p0);
                }
            }

            // Each region probes the solid at its largest triangle, a little into the cell
            // (the cell lies on the negative side of its planes)
            var probeOffset = planeNormal * (_weldEpsilon * 2);
            _regionInside.Clear();
            for (var t = 0; t < triangleCount; t++)
            {
                var region = Find(t);
                if (!_regionInside.TryGetValue(region, out var inside))
                {
                    // A region whose largest triangle is thinner than the weld tolerance is a
                    // sliver between a hull corner and the surface: its probe lands inside the
                    // solid by a hair and would claim a face that welding then folds onto the
                    // surface. Thin triangles inside real regions are unaffected.
                    // Both probes must agree: the point on the plane decides whether the plane region is
                    // inside, the point nudged into the cell separates it from the surface when the plane
                    // runs through it. A probe only inside the cell would cap faces that lie just outside
                    // the surface, because the cell side of a near-tangent plane is already solid.
                    var probe = _regionBest[region];
                    var farEnough = _regionArea[region] >= _regionBestPerimeter[region] * _weldEpsilon * 0.5f;
                    var covered = IsCoveredByCoplanar(probe, u, v);
                    var inPlane = insideTester.IsInside(probe);
                    var inCell = insideTester.IsInside(probe - probeOffset);
                    inside = farEnough && !covered && inPlane && inCell;
                    _regionInside[region] = inside;
                }

                if (!inside)
                    continue;

                if (!_regionTriangles.TryGetValue(region, out var list))
                {
                    list = [];
                    _regionTriangles[region] = list;
                }

                list.Add(t);
            }

            // A region is one planar face: emit it as a single polygon so downstream ops
            // that work per face (bevel, chunk pivots) see the cap the way the old builder
            // made it, not as a fan of triangles. Regions with holes or pinched outlines
            // fall back to their triangles.
            foreach (var (_, triangles) in _regionTriangles)
            {
                if (!TryEmitRegionPolygon(triangles, planeNormal, planeIndex))
                {
                    foreach (var t in triangles)
                    {
                        TryGetCapTriangle(t, out var p0, out var p1, out var p2);
                        EmitCap(planeNormal, planeIndex, p0, p1, p2);
                    }
                }
            }

            _regionTriangles.Clear();
        }

        private void EmitCap(Vector3 planeNormal, int planeIndex, Vector3 p0, Vector3 p1, Vector3 p2)
        {
            var cap = _polygonPool.Rent();
            cap.IsCap = true;
            cap.PlaneIndex = planeIndex;

            // A cap must be flat: welded cut ends can sit a hair off the plane, and a folded corner
            // would make the triangulated cap overlap the neighbouring surface.
            var planeOffset = _planes[planeIndex].Offset;
            p0 = ProjectOnPlane(p0, planeNormal, planeOffset);
            p1 = ProjectOnPlane(p1, planeNormal, planeOffset);
            p2 = ProjectOnPlane(p2, planeNormal, planeOffset);
            if (Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), planeNormal) < 0)
                (p1, p2) = (p2, p1);

            cap.Vertices.Add(new Vertex(p0, planeNormal));
            cap.Vertices.Add(new Vertex(p1, planeNormal));
            cap.Vertices.Add(new Vertex(p2, planeNormal));
            _polygons.Add(cap);
            _planeCapped[planeIndex] = true;
        }

        /// <summary>
        /// Merges a region's triangles into one polygon by chaining its outer edges (edges
        /// used by exactly one triangle, directed with the cap's winding). Returns false
        /// when the outline isn't one simple loop - a hole, or a pinch point - so the caller
        /// keeps the triangles instead.
        /// </summary>
        private bool TryEmitRegionPolygon(List<int> triangles, Vector3 planeNormal, int planeIndex)
        {
            if (triangles.Count == 1)
            {
                TryGetCapTriangle(triangles[0], out var q0, out var q1, out var q2);
                EmitCap(planeNormal, planeIndex, q0, q1, q2);
                return true;
            }

            // Directed edges of every triangle, wound with the plane normal; an interior edge
            // appears once in each direction, an outline edge only once.
            _directedEdges.Clear();
            foreach (var t in triangles)
            {
                var a = _capTriangles[t * 3];
                var b = _capTriangles[t * 3 + 1];
                var c = _capTriangles[t * 3 + 2];
                var pa = _capVertices[a];
                var pb = _capVertices[b];
                var pc = _capVertices[c];
                if (Vector3.Dot(Vector3.Cross(pb - pa, pc - pa), planeNormal) < 0)
                    (b, c) = (c, b);

                _directedEdges.Add((a, b));
                _directedEdges.Add((b, c));
                _directedEdges.Add((c, a));
            }

            _nextOnOutline.Clear();
            foreach (var (a, b) in _directedEdges)
            {
                if (_directedEdges.Contains((b, a)))
                    continue;

                if (!_nextOnOutline.TryAdd(a, b))
                    return false; // two outline edges leave one vertex: pinched outline
            }

            if (_nextOnOutline.Count < 3)
                return false;

            // Walk the outline; one loop must visit every outline vertex, otherwise there are holes
            var start = -1;
            foreach (var key in _nextOnOutline.Keys)
            {
                start = key;
                break;
            }

            var cap = _polygonPool.Rent();
            cap.IsCap = true;
            cap.PlaneIndex = planeIndex;
            var planeOffset = _planes[planeIndex].Offset;
            var current = start;
            for (var guard = 0; guard <= _nextOnOutline.Count; guard++)
            {
                cap.Vertices.Add(new Vertex(ProjectOnPlane(_capVertices[current], planeNormal, planeOffset), planeNormal));
                current = _nextOnOutline[current];
                if (current == start)
                    break;
            }

            if (cap.Vertices.Count != _nextOnOutline.Count)
            {
                _polygonPool.Return(cap);
                return false;
            }

            // CDT winds counter-clockwise; the cap faces away from the chunk, like EmitCap.
            if (Vector3.Dot(NewellNormal(cap), planeNormal) < 0)
                cap.Vertices.Reverse();

            _polygons.Add(cap);
            _planeCapped[planeIndex] = true;
            return true;
        }

        /// <summary>Returns the index of a cap vertex at this position, welding within the weld tolerance.</summary>
        private int AddCapVertex(Vector3 position)
        {
            var x = Vector3.Dot(position, _capU);
            var y = Vector3.Dot(position, _capV);
            var kx = (int)MathF.Floor(x / _weldEpsilon);
            var ky = (int)MathF.Floor(y / _weldEpsilon);
            for (var dy = -1; dy <= 1; dy++)
            {
                for (var dx = -1; dx <= 1; dx++)
                {
                    if (!_capBuckets.TryGetValue((kx + dx, ky + dy), out var ids))
                        continue;

                    foreach (var id in ids)
                    {
                        if (Vector3.DistanceSquared(_capVertices[id], position) < _weldEpsilonSq)
                            return id;
                    }
                }
            }

            var vertex = _capVertices.Count;
            _capVertices.Add(position);
            _capDelaunayVertices.Add(new V2d<double>(x, y));
            if (!_capBuckets.TryGetValue((kx, ky), out var bucket))
            {
                bucket = [];
                _capBuckets[(kx, ky)] = bucket;
            }

            bucket.Add(vertex);
            return vertex;
        }

        /** Adds a constraint edge once; CDT rejects duplicates and self edges. */
        private void AddCapConstraint(int a, int b)
        {
            if (a == b)
            {
                return;
            }

            if (!_capConstraintKeys.Add(PackEdge(a, b)))
            {
                return;
            }

            _capConstraints.Add(new Edge(a, b));
        }

        private static long PackEdge(int a, int b) => a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;

        private bool TryGetCapTriangle(int triangle, out Vector3 p0, out Vector3 p1, out Vector3 p2)
        {
            var start = triangle * 3;
            p0 = _capVertices[_capTriangles[start]];
            p1 = _capVertices[_capTriangles[start + 1]];
            p2 = _capVertices[_capTriangles[start + 2]];
            return true;
        }

        /// <summary>A point within the weld tolerance of a hull edge, projected onto it (same arithmetic as the contour insertion).</summary>
        private void AddEdgeCandidates(Vector3 a, Vector3 b, Vector3 ab, float lengthSq, IReadOnlyList<Vector3> points)
        {
            foreach (var point in points)
            {
                var t = Vector3.Dot(point - a, ab) / lengthSq;
                if (t <= 0 || t >= 1)
                    continue;

                var onEdge = a + ab * t;
                if (Vector3.DistanceSquared(point, onEdge) > _weldEpsilonSq)
                    continue;

                if (Vector3.DistanceSquared(onEdge, a) < _weldEpsilonSq || Vector3.DistanceSquared(onEdge, b) < _weldEpsilonSq)
                    continue;

                _edgePoints.Add((t, onEdge));
            }
        }

        /** Moves a point within the weld tolerance of the cell face onto its outline. */
        private void SnapToHull(ref Vector2 point)
        {
            var bestDistance = _weldEpsilon;
            var bestPoint = point;
            for (var i = 0; i < _hull2D.Count; i++)
            {
                var a = _hull2D[i];
                var b = _hull2D[(i + 1) % _hull2D.Count];
                var ab = b - a;
                var lengthSq = ab.LengthSquared();
                if (lengthSq < 1e-12f)
                    continue;

                var t = Math.Clamp(Vector2.Dot(point - a, ab) / lengthSq, 0f, 1f);
                var projected = a + ab * t;
                var distance = Vector2.Distance(point, projected);
                if (distance >= bestDistance)
                    continue;

                bestDistance = distance;
                bestPoint = projected;
            }

            point = bestPoint;
        }

        private Vector3 ToPlanePoint(Vector2 point, Vector3 planeNormal, float planeOffset)
            => _capU * point.X + _capV * point.Y + planeNormal * planeOffset;

        /** Clips a segment to the convex cell face in plane coordinates (Liang–Barsky). */
        private bool TryClipSegmentToHull(Vector2 a, Vector2 b, out Vector2 clippedA, out Vector2 clippedB)
        {
            clippedA = a;
            clippedB = b;
            var direction = b - a;
            var t0 = 0f;
            var t1 = 1f;
            var sign = _hullCcw ? 1f : -1f;
            for (var i = 0; i < _hull2D.Count; i++)
            {
                var p = _hull2D[i];
                var q = _hull2D[(i + 1) % _hull2D.Count];
                var edge = q - p;
                var distanceA = sign * (edge.X * (a.Y - p.Y) - edge.Y * (a.X - p.X));
                var distanceD = sign * (edge.X * direction.Y - edge.Y * direction.X);
                if (MathF.Abs(distanceD) < 1e-12f)
                {
                    if (distanceA < 0f)
                        return false;

                    continue;
                }

                var t = -distanceA / distanceD;
                if (distanceD > 0f)
                {
                    if (t > t0)
                        t0 = t;
                }
                else
                {
                    if (t < t1)
                        t1 = t;
                }

                if (t0 > t1)
                    return false;
            }

            clippedA = a + direction * t0;
            clippedB = a + direction * t1;
            return (clippedB - clippedA).LengthSquared() > 1e-12f;
        }

        private int Find(int t)
        {
            while (_regionOf[t] != t)
            {
                _regionOf[t] = _regionOf[_regionOf[t]];
                t = _regionOf[t];
            }

            return t;
        }

        private void Union(int a, int b)
        {
            a = Find(a);
            b = Find(b);
            if (a != b)
                _regionOf[a] = b;
        }

        private void AddCellEdgePoint(Vector3 position)
        {
            foreach (var known in _cellEdgePoints)
            {
                if (Vector3.DistanceSquared(known, position) < _weldEpsilonSq)
                    return;
            }

            _cellEdgePoints.Add(position);
        }

        private bool LiesInPlane(Polygon polygon, Vector3 planeNormal, float planeOffset)
        {
            foreach (var vertex in polygon.Vertices)
            {
                if (MathF.Abs(Vector3.Dot(planeNormal, vertex.Position) - planeOffset) > _onPlaneEpsilon)
                    return false;
            }

            return polygon.Vertices.Count >= 3;
        }

        /// <summary>Crossing-number test of a point against the surface polygons lying in the plane.</summary>
        private bool IsCoveredByCoplanar(Vector3 point, Vector3 u, Vector3 v)
        {
            if (_coplanar.Count == 0)
                return false;

            var px = Vector3.Dot(point, u);
            var py = Vector3.Dot(point, v);
            foreach (var polygon in _coplanar)
            {
                var inside = false;
                var vertices = polygon.Vertices;
                for (int i = 0, j = vertices.Count - 1; i < vertices.Count; j = i++)
                {
                    var ax = Vector3.Dot(vertices[i].Position, u);
                    var ay = Vector3.Dot(vertices[i].Position, v);
                    var bx = Vector3.Dot(vertices[j].Position, u);
                    var by = Vector3.Dot(vertices[j].Position, v);
                    if (ay > py != by > py && px < (bx - ax) * (py - ay) / (by - ay) + ax)
                        inside = !inside;
                }

                if (inside)
                    return true;
            }

            return false;
        }

        private static void PlaneBasis(Vector3 normal, out Vector3 u, out Vector3 v)
        {
            var helper = MathF.Abs(normal.X) < 0.9f ? Vector3.UnitX : Vector3.UnitY;
            u = Vector3.Normalize(Vector3.Cross(normal, helper));
            v = Vector3.Cross(normal, u);
        }

        /// <summary>
        /// A cell face without any surface cut lies entirely inside or outside the solid, because its plane
        /// does not cross the surface. One probe on the face decides it. The probe stays on the plane: a point
        /// nudged into the cell is already inside for a face that lies just outside the surface, which used to
        /// cap empty space around the mesh. Faces coplanar with the surface are left to the surface itself.
        /// A plane that has cuts is never closed here: its shape comes from the cut regions, and a whole-face
        /// probe would be right only by accident where a cut runs along the cell edge.
        /// </summary>
        private void CloseFacesWithoutCuts(MeshInsideTester insideTester)
        {
            foreach (var hullFace in _hull)
            {
                var planeIndex = hullFace.PlaneIndex;
                if (planeIndex < 0 || _planeCapped[planeIndex] || _planeCoplanar[planeIndex] || hullFace.Vertices.Count < 3)
                    continue;

                // A plane with cuts gets its caps from the cut regions; only a genuinely cut-less
                // face may be decided by one probe.
                if (planeIndex < _planeSegments.Count && _planeSegments[planeIndex].Count > 0)
                    continue;

                if (!insideTester.IsInside(Centroid(hullFace)))
                    continue;


                var cap = _polygonPool.Rent(hullFace);
                cap.IsCap = true;
                _polygons.Add(cap);
                _planeCapped[planeIndex] = true;
            }
        }

        private static Vector3 ProjectOnPlane(Vector3 point, Vector3 planeNormal, float planeOffset)
            => point - planeNormal * (Vector3.Dot(planeNormal, point) - planeOffset);

        private static Vector3 NewellNormal(List<Vector3> loop)
        {
            var normal = Vector3.Zero;
            for (var i = 0; i < loop.Count; i++)
            {
                var p0 = loop[i];
                var p1 = loop[(i + 1) % loop.Count];
                normal += new Vector3((p0.Y - p1.Y) * (p0.Z + p1.Z),
                                      (p0.Z - p1.Z) * (p0.X + p1.X),
                                      (p0.X - p1.X) * (p0.Y + p1.Y));
            }

            return normal;
        }

        private static Vector3 NewellNormal(Polygon polygon)
        {
            var normal = Vector3.Zero;
            var count = polygon.Vertices.Count;
            for (var i = 0; i < count; i++)
            {
                var p0 = polygon.Vertices[i].Position;
                var p1 = polygon.Vertices[(i + 1) % count].Position;
                normal += new Vector3((p0.Y - p1.Y) * (p0.Z + p1.Z),
                                      (p0.Z - p1.Z) * (p0.X + p1.X),
                                      (p0.X - p1.X) * (p0.Y + p1.Y));
            }

            return normal;
        }

        /// <summary>
        /// Merges positions within the weld tolerance (relative to the mesh extent: four
        /// cells meeting at a nearly degenerate Voronoi vertex produce corner duplicates
        /// and slivers well above float precision). The bucket size equals the tolerance,
        /// so checking the neighbouring buckets covers the full radius.
        /// </summary>
        private int GetOrAddPoint(Vector3 position)
        {
            var (kx, ky, kz) = Quantize(position);
            for (var dz = -1; dz <= 1; dz++)
            for (var dy = -1; dy <= 1; dy++)
            for (var dx = -1; dx <= 1; dx++)
            {
                // Buckets chain all their points - a bucket holds many points at this tolerance
                if (!_pointLookup.TryGetValue((kx + dx, ky + dy, kz + dz), out var candidate))
                    continue;

                while (candidate >= 0)
                {
                    if (Vector3.DistanceSquared(_positions[candidate], position) < _weldEpsilonSq)
                        return candidate;

                    candidate = _nextInBucket[candidate];
                }
            }

            var pointId = _positions.Count;
            _positions.Add(position);
            _nextInBucket.Add(_pointLookup.TryGetValue((kx, ky, kz), out var head) ? head : -1);
            _pointLookup[(kx, ky, kz)] = pointId;
            return pointId;
        }

        private (int, int, int) Quantize(Vector3 position)
        {
            return ((int)MathF.Floor(position.X * _weldGridScale),
                    (int)MathF.Floor(position.Y * _weldGridScale),
                    (int)MathF.Floor(position.Z * _weldGridScale));
        }

        private bool[] _planeCapped = [];
        private bool[] _planeCoplanar = [];
        private float _weldEpsilon;
        /// <summary>
        /// How far into the cell a cap region is tested against the solid. Off the plane so a surface lying in it
        /// can't decide the test, but far below the weld tolerance: a deeper probe beside a steep surface crosses
        /// it and keeps a sliver of empty space as cap.
        /// </summary>
        private float _probeDepth;
        private float _planeEpsilon;
        private float _onPlaneEpsilon;
        private float _weldEpsilonSq;
        private float _weldGridScale;
        private readonly List<Vector3> _hullLoop = [];
        private readonly List<Polygon> _coplanar = [];
        private readonly List<List<(Vertex From, Vertex To)>> _planeSegments = [];
        private readonly List<Vector3> _cellEdgePoints = [];
        private readonly List<int> _hullIds = [];
        private readonly List<Vector3> _capVertices = [];
        private readonly List<V2d<double>> _capDelaunayVertices = [];
        private readonly List<Edge> _capConstraints = [];
        private readonly HashSet<long> _capConstraintKeys = [];
        private readonly Dictionary<(int X, int Y), List<int>> _capBuckets = [];
        private readonly List<int> _capTriangles = [];
        private readonly List<Vector2> _hull2D = [];
        private readonly List<(Vector3 A, Vector3 B)> _capCuts = [];
        private bool _hullCcw;
        private Vector3 _capU;
        private Vector3 _capV;
        private readonly List<(float T, Vector3 Position)> _edgePoints = [];
        private readonly List<int> _regionOf = [];
        private readonly List<float> _regionArea = [];
        private readonly List<Vector3> _regionBest = [];
        private readonly List<float> _regionBestPerimeter = [];
        private readonly Dictionary<int, List<int>> _regionTriangles = [];
        private readonly HashSet<(int, int)> _directedEdges = [];
        private readonly Dictionary<int, int> _nextOnOutline = [];
        private readonly Dictionary<int, bool> _regionInside = [];
        private readonly Dictionary<(int, int), int> _edgeOwner = [];
        private readonly PolygonPool _polygonPool = new();
        private readonly List<Polygon> _polygons = [];
        private readonly List<(Vector3 Normal, float Offset)> _planes = [];
        private readonly List<Polygon> _kept = []; // source polygons by reference - never returned to the pool
        private readonly List<Polygon> _hull = [];
        private int _stamp;
        private int[] _stamps = [];
        private readonly List<Vertex> _clipScratch = [];
        private readonly List<(Vertex From, Vertex To)> _cutSegments = [];
        private readonly Dictionary<(int, int, int), int> _pointLookup = [];
        private readonly Dictionary<(int, int), int> _edgeUse = [];
        private readonly HashSet<long> _faceKeys = [];
        private readonly List<bool> _keepFace = [];
        private readonly Dictionary<int, int> _holeEdges = [];
        private readonly HashSet<(int, int)> _unfilledEdges = [];
        private readonly Dictionary<int, List<(int Other, (int, int) Key)>> _boundaryAdjacency = [];
        private readonly Dictionary<(int, int), int> _boundaryFaceOfEdge = [];
        private readonly List<int> _fallbackLoop = [];
        private readonly HashSet<(int, int)> _fallbackUsedEdges = [];
        private readonly HashSet<int> _surfaceHoleEdges = [];
        private readonly HashSet<int> _holeUsed = [];
        private readonly HashSet<int> _openEdgePoints = [];
        private readonly List<(float T, int Point)> _pointsOnOpenEdge = [];
        private readonly List<int> _splitCorners = [];
        private readonly List<Vector3> _splitNormals = [];
        private readonly List<int> _splitFaceOffsets = [];
        private readonly List<int> _holeLoop = [];
        private readonly List<int> _nextInBucket = [];
        private int[] _order = [];
        private float[] _distances = [];
        private readonly List<Vector3> _positions = [];
        private readonly List<int> _corners = [];
        private readonly List<Vector3> _normals = [];
        private readonly List<int> _faceOffsets = [];
        private readonly List<bool> _isCap = [];
        private readonly List<int> _faceSources = [];
    }

    /// <summary>
    /// Read-only view of the source mesh for the cell builders: clip-ready polygons, their
    /// AABBs, the mesh bounds, and a uniform grid so a cell only touches the polygons in
    /// its region instead of the whole mesh.
    /// </summary>
    private sealed class SourceIndex
    {
        public SourceIndex(Geometry source, GeometryAttribute<Vector3>? cornerNormals)
        {
            var offsets = source.PrimitiveVertexOffsets;
            var corners = source.VertexPoints;
            var polygons = new List<Polygon>(source.PrimitiveCount);
            var triangulator = new PolygonTriangulator();
            Min = new Vector3(float.MaxValue);
            Max = new Vector3(float.MinValue);

            for (var faceIndex = 0; faceIndex < source.PrimitiveCount; faceIndex++)
            {
                var start = offsets[faceIndex];
                var end = offsets[faceIndex + 1];

                // A concave face or one that uses an edge twice (the bridge slit [Extrude] splices between a
                // cap and its holes) is weakly simple: a cut through the slit or a notch can leave its two
                // halves unpaired, and the open edge then shows up as surface in empty space. Splitting such
                // faces into triangles first avoids that. The pieces keep the source face for attribute
                // interpolation; convex faces keep their corners, so common quad meshes are untouched.
                var cornerCount = end - start;

                // A cap spliced by [Extrude] has a zero-width keyhole slit instead of a real hole.
                // Rebuild it as triangles around an actual hole first, so the surface is closed with
                // the hole wall and cells near the old slit don't inherit that degenerate topology.
                if (cornerCount > 4 && TrySplitKeyholeCap(source, corners, cornerNormals, start, end, faceIndex, polygons))
                    continue;

                if (cornerCount > 3
                    && (HasRepeatedEdge(corners, start, end) || IsConcave(source.Positions, corners, start, end))
                    && triangulator.TryDelaunay(source.Positions, corners, start, end))
                {
                    foreach (var triangle in triangulator.Triangles)
                    {
                        var piece = new Polygon { IsCap = false, SourceFace = faceIndex };
                        AddCorner(piece, source, corners, cornerNormals, start + triangle.X);
                        AddCorner(piece, source, corners, cornerNormals, start + triangle.Y);
                        AddCorner(piece, source, corners, cornerNormals, start + triangle.Z);
                        polygons.Add(piece);
                    }

                    continue;
                }

                var polygon = new Polygon { IsCap = false, SourceFace = faceIndex };
                for (var c = start; c < end; c++)
                    AddCorner(polygon, source, corners, cornerNormals, c);

                polygons.Add(polygon);
            }

            _polygons = polygons.ToArray();
            _polygonMin = new Vector3[_polygons.Length];
            _polygonMax = new Vector3[_polygons.Length];
            for (var polygonIndex = 0; polygonIndex < _polygons.Length; polygonIndex++)
            {
                var min = new Vector3(float.MaxValue);
                var max = new Vector3(float.MinValue);
                foreach (var vertex in _polygons[polygonIndex].Vertices)
                {
                    min = Vector3.Min(min, vertex.Position);
                    max = Vector3.Max(max, vertex.Position);
                }

                _polygonMin[polygonIndex] = min;
                _polygonMax[polygonIndex] = max;
                Min = Vector3.Min(Min, min);
                Max = Vector3.Max(Max, max);
            }

            // Padded a hair so the hull box strictly contains every vertex: a box plane through
            // a vertex or edge would make cut endpoints and hull corners coincide, leaving
            // duplicate constraints and zero-area triangles. This is far below the weld
            // tolerance, so it never changes which cap regions count as inside.
            var padding = new Vector3(1e-6f);
            Min -= padding;
            Max += padding;

            // Uniform grid: roughly one cell per few polygons along each axis
            var extent = Max - Min;
            var resolution = Math.Clamp((int)MathF.Ceiling(MathF.Cbrt(_polygons.Length / 4f)), 1, 64);
            _gridResolution = resolution;
            _cellSize = new Vector3(MathF.Max(extent.X, 1e-6f) / resolution,
                                    MathF.Max(extent.Y, 1e-6f) / resolution,
                                    MathF.Max(extent.Z, 1e-6f) / resolution);

            var cellLists = new List<int>[resolution * resolution * resolution];
            for (var faceIndex = 0; faceIndex < _polygons.Length; faceIndex++)
            {
                ToGrid(_polygonMin[faceIndex], out var x0, out var y0, out var z0);
                ToGrid(_polygonMax[faceIndex], out var x1, out var y1, out var z1);
                for (var z = z0; z <= z1; z++)
                for (var y = y0; y <= y1; y++)
                for (var x = x0; x <= x1; x++)
                {
                    var cell = (z * resolution + y) * resolution + x;
                    (cellLists[cell] ??= []).Add(faceIndex);
                }
            }

            // Flatten into CSR for allocation-free lookup
            _gridOffsets = new int[cellLists.Length + 1];
            for (var i = 0; i < cellLists.Length; i++)
            {
                _gridOffsets[i + 1] = _gridOffsets[i] + (cellLists[i]?.Count ?? 0);
            }

            _gridEntries = new int[_gridOffsets[^1]];
            for (var i = 0; i < cellLists.Length; i++)
            {
                cellLists[i]?.CopyTo(_gridEntries, _gridOffsets[i]);
            }
        }

        /// <summary>
        /// Splits a keyhole cap (outer outline with one hole spliced in through two bridge edges) into
        /// triangles around a real hole. The corner list has exactly two points twice: the outer bridge
        /// point P = [a, b] and the hole start C = [c, d] with a &lt; c &lt; d &lt; b. The outer loop is the
        /// part outside C, the hole loop is [c, d). Both are fed to a CDT that keeps the area between
        /// them and drops the hole. This removes the zero-width slit from the surface entirely.
        /// </summary>
        private static bool TrySplitKeyholeCap(Geometry source, int[] corners, GeometryAttribute<Vector3>? cornerNormals,
                                               int start, int end, int faceIndex, List<Polygon> polygons)
        {
            var first = new Dictionary<int, int>();
            var second = new Dictionary<int, int>();
            for (var corner = start; corner < end; corner++)
            {
                var point = corners[corner];
                if (first.ContainsKey(point))
                {
                    second[point] = corner;
                }
                else
                {
                    first[point] = corner;
                }
            }

            if (second.Count != 2)
                return false;

            // The two duplicated points are the outer bridge corner P and the hole start C. Which is
            // which depends on where the hole was spliced in: the hole's two occurrences are nested
            // inside the outer pair's, so determine the nesting instead of assuming an order.
            var duplicated = new List<int>(second.Keys);
            var x1 = first[duplicated[0]];
            var x2 = second[duplicated[0]];
            if (x1 > x2)
                (x1, x2) = (x2, x1);

            var y1 = first[duplicated[1]];
            var y2 = second[duplicated[1]];
            if (y1 > y2)
                (y1, y2) = (y2, y1);

            int a, b, c, d;
            if (x1 < y1 && y2 < x2)
            {
                (a, b) = (x1, x2); // outer bridge
                (c, d) = (y1, y2); // hole
            }
            else if (y1 < x1 && x2 < y2)
            {
                (a, b) = (y1, y2);
                (c, d) = (x1, x2);
            }
            else
            {
                return false;
            }

            var outerCorners = new List<int>();
            for (var corner = b; corner < end; corner++)
                outerCorners.Add(corner);
            for (var corner = start; corner < a; corner++)
                outerCorners.Add(corner);
            var holeCorners = new List<int>();
            for (var corner = c; corner < d; corner++)
                holeCorners.Add(corner);

            if (outerCorners.Count < 3 || holeCorners.Count < 3)
                return false;

            var normal = LoopNormal(outerCorners.ConvertAll(corner => source.Positions[corners[corner]]));
            if (normal.LengthSquared() < 1e-20f)
                return false;

            normal = Vector3.Normalize(normal);
            var axis = MathF.Abs(normal.X) > MathF.Abs(normal.Y)
                           ? (MathF.Abs(normal.X) > MathF.Abs(normal.Z) ? 0 : 2)
                           : (MathF.Abs(normal.Y) > MathF.Abs(normal.Z) ? 1 : 2);
            var u = (axis + 1) % 3;
            var v = (axis + 2) % 3;

            var vertices = new List<V2d<double>>(outerCorners.Count + holeCorners.Count);
            var positions = new List<Vector3>(outerCorners.Count + holeCorners.Count);
            AddLoop(outerCorners);
            var holeStart = vertices.Count;
            AddLoop(holeCorners);

            var constraints = new List<Edge>();
            for (var i = 0; i < outerCorners.Count; i++)
                constraints.Add(new Edge(i, (i + 1) % outerCorners.Count));
            for (var i = 0; i < holeCorners.Count; i++)
                constraints.Add(new Edge(holeStart + i, holeStart + (i + 1) % holeCorners.Count));

            Triangulation<double> cdt;
            try
            {
                cdt = new Triangulation<double>();
                cdt.InsertVertices(vertices);
                cdt.InsertEdges(constraints);
                cdt.EraseOuterTrianglesAndHoles();
            }
            catch (Exception)
            {
                return false;
            }

            var triangleCount = 0;
            foreach (var triangle in cdt.Triangles.Span)
            {
                if (triangle.V0 < 0 || triangle.V1 < 0 || triangle.V2 < 0
                    || triangle.V0 >= positions.Count || triangle.V1 >= positions.Count || triangle.V2 >= positions.Count)
                    continue;

                var p0 = positions[triangle.V0];
                var p1 = positions[triangle.V1];
                var p2 = positions[triangle.V2];
                var triangleNormal = Vector3.Cross(p1 - p0, p2 - p0);
                if (triangleNormal.LengthSquared() < 1e-20f)
                    continue;

                if (Vector3.Dot(triangleNormal, normal) < 0)
                    (p1, p2) = (p2, p1);

                var pieceNormal = Vector3.Normalize(Vector3.Cross(p1 - p0, p2 - p0));
                var piece = new Polygon { IsCap = false, SourceFace = faceIndex };
                piece.Vertices.Add(new Vertex(p0, pieceNormal));
                piece.Vertices.Add(new Vertex(p1, pieceNormal));
                piece.Vertices.Add(new Vertex(p2, pieceNormal));
                polygons.Add(piece);
                triangleCount++;
            }

            return triangleCount > 0;

            void AddLoop(List<int> loopCorners)
            {
                foreach (var corner in loopCorners)
                {
                    var position = source.Positions[corners[corner]];
                    vertices.Add(new V2d<double>(position[u], position[v]));
                    positions.Add(position);
                }
            }
        }

        private static Vector3 LoopNormal(List<Vector3> loop)
        {
            var normal = Vector3.Zero;
            for (var i = 0; i < loop.Count; i++)
            {
                var a = loop[i];
                var b = loop[(i + 1) % loop.Count];
                normal += new Vector3((a.Y - b.Y) * (a.Z + b.Z),
                                      (a.Z - b.Z) * (a.X + b.X),
                                      (a.X - b.X) * (a.Y + b.Y));
            }

            return normal;
        }

        private static void AddCorner(Polygon polygon, Geometry source, int[] corners, GeometryAttribute<Vector3>? cornerNormals, int corner)
        {
            var position = source.Positions[corners[corner]];
            var normal = cornerNormals != null ? cornerNormals.Values[corner] : Vector3.Zero;
            polygon.Vertices.Add(new Vertex(position, normal));
        }

        /** True if the outline turns both ways in its dominant projection; a fan would cover its outside. */
        private static bool IsConcave(Vector3[] positions, int[] corners, int start, int end)
        {
            var normal = PolygonTriangulator.GetFaceNormal(positions, corners, start, end);
            if (normal.LengthSquared() < 1e-20f)
                return true;

            var axis = PolygonTriangulator.DominantAxis(normal);
            var cornerCount = end - start;
            var sign = 0;
            for (var corner = 0; corner < cornerCount; corner++)
            {
                var p0 = PolygonTriangulator.Project(positions, corners, start + corner, axis);
                var p1 = PolygonTriangulator.Project(positions, corners, start + (corner + 1) % cornerCount, axis);
                var p2 = PolygonTriangulator.Project(positions, corners, start + (corner + 2) % cornerCount, axis);
                var cross = (p1.X - p0.X) * (p2.Y - p1.Y) - (p1.Y - p0.Y) * (p2.X - p1.X);
                if (MathF.Abs(cross) <= 1e-12f)
                    continue;

                var currentSign = cross > 0 ? 1 : -1;
                if (sign == 0)
                {
                    sign = currentSign;
                }
                else if (sign != currentSign)
                {
                    return true;
                }
            }

            return false;
        }

        /** True if the face uses an edge twice, i.e. its outline is weakly simple and cannot be clipped safely. */
        private bool HasRepeatedEdge(int[] corners, int start, int end)
        {
            _edgeKeys.Clear();
            for (var corner = start; corner < end; corner++)
            {
                var a = corners[corner];
                var b = corners[corner + 1 == end ? start : corner + 1];
                if (a == b)
                    return true;

                var key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                if (!_edgeKeys.Add(key))
                    return true;
            }

            return false;
        }

        public Vector3 Min { get; }
        public Vector3 Max { get; }
        public float Extent => MathF.Max(MathF.Max(Max.X - Min.X, Max.Y - Min.Y), Max.Z - Min.Z);
        public int PolygonCount => _polygons.Length;

        /// <summary>The padded mesh bounding box as six outward-facing quads - the seed for a cell hull.</summary>
        public void AddBoundsBox(List<Polygon> target, PolygonPool pool)
        {
            var min = Min;
            var max = Max;
            Span<Vector3> c = stackalloc Vector3[8];
            c[0] = new Vector3(min.X, min.Y, min.Z);
            c[1] = new Vector3(max.X, min.Y, min.Z);
            c[2] = new Vector3(max.X, max.Y, min.Z);
            c[3] = new Vector3(min.X, max.Y, min.Z);
            c[4] = new Vector3(min.X, min.Y, max.Z);
            c[5] = new Vector3(max.X, min.Y, max.Z);
            c[6] = new Vector3(max.X, max.Y, max.Z);
            c[7] = new Vector3(min.X, max.Y, max.Z);
            AddQuad(target, pool, c[0], c[3], c[2], c[1]); // -Z
            AddQuad(target, pool, c[4], c[5], c[6], c[7]); // +Z
            AddQuad(target, pool, c[0], c[1], c[5], c[4]); // -Y
            AddQuad(target, pool, c[3], c[7], c[6], c[2]); // +Y
            AddQuad(target, pool, c[0], c[4], c[7], c[3]); // -X
            AddQuad(target, pool, c[1], c[2], c[6], c[5]); // +X
        }

        private static void AddQuad(List<Polygon> target, PolygonPool pool, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            var polygon = pool.Rent();
            polygon.Vertices.Add(new Vertex(a, Vector3.Zero));
            polygon.Vertices.Add(new Vertex(b, Vector3.Zero));
            polygon.Vertices.Add(new Vertex(c, Vector3.Zero));
            polygon.Vertices.Add(new Vertex(d, Vector3.Zero));
            target.Add(polygon);
        }

        /// <summary>
        /// Sorts the source polygons of the cell region into <paramref name="kept"/> (entirely
        /// inside every plane, referenced without copying) and <paramref name="toClip"/>
        /// (straddling at least one plane, rented copies). Grid cells and polygons that lie
        /// outside any plane are rejected by their AABB before a single vertex is touched.
        /// </summary>
        public void CollectCandidates(Vector3 boxMin, Vector3 boxMax, List<(Vector3 Normal, float Offset)> planes, float planeEpsilon,
                                      List<Polygon> kept, List<Polygon> toClip, PolygonPool pool,
                                      ref int stamp, ref int[] stamps)
        {
            if (stamps.Length < _polygons.Length)
                stamps = new int[_polygons.Length];

            stamp++;
            ToGrid(boxMin, out var x0, out var y0, out var z0);
            ToGrid(boxMax, out var x1, out var y1, out var z1);
            for (var z = z0; z <= z1; z++)
            for (var y = y0; y <= y1; y++)
            for (var x = x0; x <= x1; x++)
            {
                var cell = (z * _gridResolution + y) * _gridResolution + x;
                if (_gridOffsets[cell + 1] == _gridOffsets[cell])
                    continue; // empty cells are the majority of a boundary cell's AABB - skip before any plane math

                var gridMin = Min + new Vector3(x * _cellSize.X, y * _cellSize.Y, z * _cellSize.Z);
                var gridMax = gridMin + _cellSize;
                if (IsBoxOutsideAnyPlane(gridMin, gridMax, planes, planeEpsilon))
                    continue;

                for (var e = _gridOffsets[cell]; e < _gridOffsets[cell + 1]; e++)
                {
                    var faceIndex = _gridEntries[e];
                    if (stamps[faceIndex] == stamp)
                        continue;

                    stamps[faceIndex] = stamp;
                    var pMin = _polygonMin[faceIndex];
                    var pMax = _polygonMax[faceIndex];
                    if (pMax.X < boxMin.X || pMin.X > boxMax.X
                        || pMax.Y < boxMin.Y || pMin.Y > boxMax.Y
                        || pMax.Z < boxMin.Z || pMin.Z > boxMax.Z)
                        continue;

                    if (IsBoxOutsideAnyPlane(pMin, pMax, planes, planeEpsilon))
                        continue;

                    var polygon = _polygons[faceIndex];
                    if (IsPolygonInsideAllPlanes(polygon, planes, planeEpsilon))
                        kept.Add(polygon);
                    else
                        toClip.Add(pool.Rent(polygon));
                }
            }
        }

        /// <summary>Conservative box-vs-halfspace test using the box corner nearest to each plane.</summary>
        private static bool IsBoxOutsideAnyPlane(Vector3 min, Vector3 max, List<(Vector3 Normal, float Offset)> planes, float planeEpsilon)
        {
            foreach (var (n, offset) in planes)
            {
                var nearest = new Vector3(n.X > 0 ? min.X : max.X,
                                          n.Y > 0 ? min.Y : max.Y,
                                          n.Z > 0 ? min.Z : max.Z);
                if (Vector3.Dot(n, nearest) - offset > planeEpsilon)
                    return true;
            }

            return false;
        }

        private static bool IsPolygonInsideAllPlanes(Polygon polygon, List<(Vector3 Normal, float Offset)> planes, float planeEpsilon)
        {
            foreach (var (n, offset) in planes)
            {
                foreach (var vertex in polygon.Vertices)
                {
                    if (Vector3.Dot(n, vertex.Position) - offset > planeEpsilon)
                        return false;
                }
            }

            return true;
        }

        private void ToGrid(Vector3 position, out int x, out int y, out int z)
        {
            var local = position - Min;
            x = Math.Clamp((int)(local.X / _cellSize.X), 0, _gridResolution - 1);
            y = Math.Clamp((int)(local.Y / _cellSize.Y), 0, _gridResolution - 1);
            z = Math.Clamp((int)(local.Z / _cellSize.Z), 0, _gridResolution - 1);
        }

        private readonly Polygon[] _polygons;
        private readonly HashSet<long> _edgeKeys = [];
        private readonly Vector3[] _polygonMin;
        private readonly Vector3[] _polygonMax;
        private readonly int _gridResolution;
        private readonly Vector3 _cellSize;
        private readonly int[] _gridOffsets;
        private readonly int[] _gridEntries;
    }

    /// <summary>Recycles polygon objects across cells - cloning the whole mesh per cell otherwise dominates GC.</summary>
    private sealed class PolygonPool
    {
        public Polygon Rent()
        {
            if (_free.Count == 0)
                return new Polygon();

            var polygon = _free[^1];
            _free.RemoveAt(_free.Count - 1);
            polygon.Vertices.Clear();
            polygon.IsCap = false;
            polygon.PlaneIndex = -1;
            polygon.SourceFace = -1;
            return polygon;
        }

        public Polygon Rent(Polygon template)
        {
            var polygon = Rent();
            polygon.IsCap = template.IsCap;
            polygon.PlaneIndex = template.PlaneIndex;
            polygon.SourceFace = template.SourceFace;
            polygon.Vertices.AddRange(template.Vertices);
            return polygon;
        }

        public void Return(Polygon polygon) => _free.Add(polygon);

        public void ReturnAll(List<Polygon> polygons)
        {
            _free.AddRange(polygons);
            polygons.Clear();
        }

        private readonly List<Polygon> _free = [];
    }

    private readonly record struct Vertex(Vector3 Position, Vector3 Normal)
    {
        public static Vertex Lerp(in Vertex a, in Vertex b, float t)
        {
            var normal = Vector3.Lerp(a.Normal, b.Normal, t);
            if (normal.LengthSquared() > 1e-10f)
                normal = Vector3.Normalize(normal);
            return new Vertex(Vector3.Lerp(a.Position, b.Position, t), normal);
        }
    }

    private sealed class Polygon
    {
        public readonly List<Vertex> Vertices = [];
        public bool IsCap;
        public int PlaneIndex = -1; // for caps: which cell plane created them; -1 for surface and box faces
        public int SourceFace = -1;
    }

    private const float ClipToleranceFactor = 1e-6f; // of the mesh extent; below this a vertex counts as lying in the plane
    private const float OnPlaneToleranceFactor = 1e-5f; // of the mesh extent; edges within this are cut boundaries
    private const float WeldToleranceFactor = 1e-3f; // of the mesh extent; slivers below that merge
    private const float DegenerateEpsilonSq = 1e-7f * 1e-7f;

    public bool TryGetProgress(out float progress) => _asyncComputation.TryGetUiProgress(out progress);

    private readonly Geometry _output = new();
    private readonly AsyncComputation<Geometry> _asyncComputation = new();
    private readonly ResultChangePulse _resultChange = new();
    private readonly List<Vector3> _seeds = [];
    private readonly GeometryStats _sourceStats = new();

    [Input(Guid = "31c7e9d4-85f2-4a60-b1c8-6d0a5e3f9b27")]
    public readonly InputSlot<Geometry> Geometry = new();

    [Input(Guid = "84a2f6c0-19db-4e75-93a4-c7e1b8d25f06")]
    public readonly InputSlot<StructuredList> Points = new();

    [Input(Guid = "5e0d8b36-a2c7-4f91-b840-97c3e6d1a528")]
    public readonly InputSlot<bool> Async = new();

    [Input(Guid = "7c4e1b90-52d8-4a36-9f1e-b8d0a6c3e574")]
    public readonly InputSlot<bool> FillInterior = new();

    /** The op works on the polygons; the curves are appended to its result unchanged. */
    private readonly GeometryPolygonFilter _polygons = new();
    private readonly GeometryCurvePassThrough _curves = new();
}
