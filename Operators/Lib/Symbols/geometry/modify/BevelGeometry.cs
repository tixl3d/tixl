using Lib.Utils;
using System;
using System.Collections.Generic;
using System.Threading;
using T3.Core.Utils;

namespace Lib.geometry.modify;

/// <summary>
/// Edge bevel for Geometry: every face is inset, every edge becomes a profile strip between its two
/// inset faces, and every vertex becomes a patch closing the corner. Faces meeting at less than the
/// flat angle are merged first, so flat edges get no strip.
///
/// Every new point takes the point attributes of the source point it bevels. Inset faces keep the primitive
/// attributes of their source face, edge strips take those of one of their two faces and corner patches those of a
/// face at the corner. A selection limits which edges are beveled; other edges only get shorter where a bevel ends.
/// Border edges have no second face to connect to. BevelCorners keeps them in place and rounds the corners between them.
/// SetBevel names an attribute that marks the edge strips and corner patches.
/// Vertex attributes except the Color and part attributes are dropped, since the corners and parts are rebuilt.
/// </summary>
[Guid("dbaeebea-8d46-416f-9624-867af10d9c07")]
internal sealed class BevelGeometry : Instance<BevelGeometry>, IProgressProvider, IStatusProvider, ICustomDropdownHolder
{
    private enum Methods
    {
        Fast,
        StraightSkeleton,
    }

    private readonly record struct Settings(float Width, int Segments, float Roundness, bool FlatShading, bool RoundCorners, bool BevelCorners,
                                            Methods Method, float FlatAngle, string SelectionName, string BevelAttribute);

    [Output(Guid = "48342188-0139-4ea4-943d-a5b5d59b7a4a")]
    public readonly Slot<Geometry> Result = new();

    /// <summary>True for one evaluation after Result received a new geometry, e.g. when an async computation finished.</summary>
    [Output(Guid = "c7a8a9cf-59a2-48e9-9a2f-f99c67f73824")]
    public readonly Slot<bool> HasChanged = new();

    public BevelGeometry()
    {
        Result.UpdateAction = Update;
        HasChanged.UpdateAction = UpdateHasChanged;
    }

    private void UpdateHasChanged(EvaluationContext context) => _resultChange.Update(context, Result, HasChanged);

    private void Update(EvaluationContext context)
    {
        var original = Geometry.GetValue(context);
        var source = original != null ? _polygons.GetPolygons(original) : null;
        var selectionValue = GeometryAttributeChoices.ToSelectionValue(Selection.GetValue(context) ?? string.Empty);
        _lastSource = original;
        _statusMessage = string.Empty;

        // Null bevels every edge
        var isNamed = !string.IsNullOrWhiteSpace(selectionValue) && !GeometryAttributeChoices.IsAll(selectionValue);
        var selectionName = isNamed ? selectionValue : null;
        if (string.IsNullOrWhiteSpace(selectionValue) && source != null && GeometryAttributeChoices.HasFloatAttribute(source, GeometryAttributeNames.Selection))
            selectionName = GeometryAttributeNames.Selection;

        var settings = new Settings(Width.GetValue(context),
                                    Math.Clamp(Segments.GetValue(context), 1, 16),
                                    Math.Clamp(Roundness.GetValue(context), 0f, 1f),
                                    FlatShading.GetValue(context),
                                    RoundCorners.GetValue(context),
                                    BevelCorners.GetValue(context),
                                    (Methods)Math.Clamp(Method.GetValue(context), 0, (int)Methods.StraightSkeleton),
                                    Math.Clamp(FlatAngle.GetValue(context), 0f, 90f),
                                    selectionName,
                                    SetBevel.GetValue(context)?.Trim() ?? string.Empty);
        var isNameMissing = isNamed && source != null && !GeometryAttributeChoices.HasFloatAttribute(source, selectionValue);
        if (isNameMissing)
            _statusMessage = $"No float attribute '{selectionValue}'; nothing is beveled.";

        if (source == null || source.PrimitiveCount == 0 || settings.Width <= 0 || isNameMissing)
        {
            Result.Value = original;
            _resultChange.Mark();
            return;
        }

        if (Async.GetValue(context))
        {
            // Keyed on the input, not on the polygon subset: that is a new object every frame when the input has curves,
            // which would restart the job each frame so it never finishes
            var inputsVersion = HashCode.Combine(original!.Version, original.GetHashCode(), settings);
            var result = _asyncComputation.Update(context, Result, inputsVersion,
                                                  token =>
                                                  {
                                                      var target = new Geometry();
                                                      return Build(target, source, settings, token) ? target : source;
                                                  });
            Result.Value = result != null ? _curves.Combine(result, original) : original;
            if (_asyncComputation.HasNewResult)
                _resultChange.Mark();

            return;
        }

        _asyncComputation.WaitForPending(Result);
        var hasBevels = Build(_output, source, settings, CancellationToken.None);
        Result.Value = hasBevels ? _curves.Combine(_output, original) : original;
        _resultChange.Mark();
    }

    /// <returns>False if the selection contains nothing to bevel; the target is then untouched.</returns>
    private bool Build(Geometry target, Geometry source, Settings settings, CancellationToken token)
    {
        var isLimited = TryCollectBeveledPairs(source, settings);
        if (isLimited && _beveledPairs.Count == 0 && _outlinePoints.Count == 0)
            return false;

        _meshFaceSources.Clear();
        var mesh = settings.FlatAngle > 0 ? MergeFlatFaces(source, settings.FlatAngle, isLimited) : source;
        if (ReferenceEquals(mesh, source))
        {
            _meshFaceSources.Clear();

            // Without merging, mesh faces are the input faces
            for (var faceIndex = 0; faceIndex < source.PrimitiveCount; faceIndex++)
                _meshFaceSources.Add(faceIndex);
        }

        _outPositions.Clear();
        _outNormals.Clear();
        _outFaceOffsets.Clear();
        _outCorners.Clear();
        _outCornerNormals.Clear();
        _polygon.Clear(); // a cancelled build can leave corners behind
        _polygonNormals.Clear();
        _outPointSources.Clear();
        _outFaceSources.Clear();
        _currentSourcePoint = -1;
        _currentSourceFace = -1;
        _outFaceOffsets.Add(0);

        ComputeFaceNormals(mesh, ref _faceNormals);
        _asyncComputation.ReportProgress(0.05f);
        if (_insetPointIds.Length != mesh.VertexCount)
            _insetPointIds = new int[mesh.VertexCount];

        if (isLimited)
            BuildSelectedEdges(mesh, settings, token);
        else
            BuildAllEdges(mesh, settings, token);

        target.Positions = _outPositions.ToArray();
        target.PrimitiveVertexOffsets = _outFaceOffsets.ToArray();
        target.SetAllPrimitiveKinds(PrimitiveKinds.Polygon);
        target.VertexPoints = _outCorners.ToArray();
        target.Parts = [];
        target.Attributes.Clear();
        CarrySourceAttributes(source, target, settings.BevelAttribute);
        MarkBevels(target, settings.BevelAttribute);
        if (!settings.FlatShading)
        {
            // Without the attribute, the compile step falls back to per-face normals - the hard/faceted look.
            var normals = target.Attributes.GetOrCreate<Vector3>(GeometryAttributeNames.Normal, AttributeDomain.Vertex, _outCorners.Count);
            _outCornerNormals.CopyTo(normals.Values);
        }

        target.InvalidateTopologyCaches();
        return true;
    }

    private void BuildAllEdges(Geometry mesh, Settings settings, CancellationToken token)
    {
        var offsets = mesh.PrimitiveVertexOffsets;
        var edges = mesh.Edges;
        var segments = settings.Segments;

        // --- A: inset point per input corner --------------------------------
        if (settings.Method == Methods.StraightSkeleton)
        {
            InsetBySkeleton(mesh, settings.Width, token);
        }
        else
        {
            InsetFast(mesh, settings.Width);
        }

        // --- B: inset faces (same winding as the source) --------------------
        for (var faceIndex = 0; faceIndex < mesh.PrimitiveCount; faceIndex++)
        {
            var start = offsets[faceIndex];
            var end = offsets[faceIndex + 1];
            for (var c = start; c < end; c++)
            {
                _polygon.Add(_insetPointIds[c]);
            }

            _currentSourceFace = faceIndex;
            AddPolygon(_polygon);
        }

        _insetFaceCount = _outFaceSources.Count;

        // --- C: edge strips --------------------------------------------------
        // ring point ids per edge and end vertex, ordered from Face0's inset to Face1's
        var edgeRings = new Dictionary<(int EdgeIndex, int PointId), int[]>();
        _ringsByEnds.Clear();

        for (var edgeIndex = 0; edgeIndex < edges.Edges.Length; edgeIndex++)
        {
            token.ThrowIfCancellationRequested();
            _asyncComputation.ReportProgress(0.15f + 0.55f * edgeIndex / edges.Edges.Length);
            var edge = edges.Edges[edgeIndex];
            if (edge.Face1 < 0)
                continue; // boundary edge - nothing to connect

            var ringA = BuildEndRing(mesh, edge, edge.PointA, segments, settings.Roundness, edgeRings, edgeIndex);
            var ringB = BuildEndRing(mesh, edge, edge.PointB, segments, settings.Roundness, edgeRings, edgeIndex);
            AddEdgeStrip(mesh, edge, ringA, ringB, segments);
        }

        // --- D: corner fans --------------------------------------------------
        token.ThrowIfCancellationRequested();
        _asyncComputation.ReportProgress(0.7f);
        CollectPointFirstFaces(mesh);
        BuildCornerFans(mesh, edgeRings, segments, settings.Roundness, settings.RoundCorners);
    }

    private void AddEdgeStrip(Geometry mesh, EdgeTopology.Edge edge, int[] ringA, int[] ringB, int segments)
    {
        if (ringA == ringB)
            return; // the edge collapsed in both inset faces

        // Face0 traverses the edge either A->B or B->A; the strip must run opposite
        // to Face0's inset edge to face outward.
        var startRing = TraversesInOrder(mesh, edge.Face0, edge.PointA, edge.PointB) ? ringA : ringB;
        var endRing = startRing == ringA ? ringB : ringA;
        _currentSourceFace = edge.Face0;

        for (var s = 0; s < segments; s++)
        {
            AddStripCorner(endRing, s);
            AddStripCorner(startRing, s);
            AddStripCorner(startRing, s + 1);
            AddStripCorner(endRing, s + 1);
            AddPolygon(_polygon);
        }

        return;

        // The ends of a profile can be shared with other faces, so their normal comes from the strip's own faces
        void AddStripCorner(int[] ring, int s)
        {
            _polygon.Add(ring[s]);
            _polygonNormals.Add(s == 0 ? _faceNormals[edge.Face0]
                                : s == segments ? _faceNormals[edge.Face1]
                                : _outNormals[ring[s]]);
        }
    }

    /// <summary>
    /// Finds the edges the selection limits the bevel to, as point pairs. Weights on points or vertices select the edges
    /// with both ends selected, weights on faces or parts the edges next to a selected face, weights on edges those edges.
    /// Flat edges never get a strip. For BevelCorners, also collects the selected points on borders.
    /// </summary>
    /// <returns>False if every edge is beveled and no border has to stay in place, so the bevel isn't limited.</returns>
    private bool TryCollectBeveledPairs(Geometry source, Settings settings)
    {
        _beveledPairs.Clear();
        _outlinePoints.Clear();
        if (settings.SelectionName == null && !settings.BevelCorners)
            return false;

        var name = settings.SelectionName;
        var attributes = source.Attributes;
        var edges = source.Edges.Edges;
        GeometryAttribute<float> edgeWeights = null;
        var usesPoints = false;
        if (name != null)
        {
            attributes.TryGet(name, AttributeDomain.Edge, out edgeWeights);
            usesPoints = attributes.TryGet<float>(name, AttributeDomain.Point, out _) || attributes.TryGet<float>(name, AttributeDomain.Vertex, out _);
        }

        if (edgeWeights == null)
            _selection.Collect(source, usesPoints ? AttributeDomain.Point : AttributeDomain.Primitive, name ?? GeometryAttributeChoices.All);

        ComputeFaceNormals(source, ref _faceNormals);
        var minCos = MathF.Cos(settings.FlatAngle * MathF.PI / 180f);
        var isLimited = false;
        for (var edgeIndex = 0; edgeIndex < edges.Length; edgeIndex++)
        {
            var edge = edges[edgeIndex];
            if (edge.Face1 < 0)
            {
                if (settings.BevelCorners)
                    CollectOutlinePoints(edge, edgeIndex);

                continue;
            }

            var isSelected = edgeWeights != null
                                 ? edgeIndex < edgeWeights.Values.Length && edgeWeights.Values[edgeIndex] >= 0.5f
                                 : usesPoints
                                     ? _selection.IsSelected(edge.PointA) && _selection.IsSelected(edge.PointB)
                                     : _selection.IsSelected(edge.Face0) || _selection.IsSelected(edge.Face1);
            if (!isSelected)
            {
                isLimited = true;
                continue;
            }

            if (settings.FlatAngle <= 0 || Vector3.Dot(_faceNormals[edge.Face0], _faceNormals[edge.Face1]) < minCos)
                _beveledPairs.Add((edge.PointA, edge.PointB));
        }

        return isLimited || _outlinePoints.Count > 0;

        void CollectOutlinePoints(EdgeTopology.Edge edge, int edgeIndex)
        {
            if (IsPointSelected(edge.PointA))
                _outlinePoints.Add(edge.PointA);

            if (IsPointSelected(edge.PointB))
                _outlinePoints.Add(edge.PointB);

            return;

            bool IsPointSelected(int pointId) => edgeWeights != null
                                                     ? edgeIndex < edgeWeights.Values.Length && edgeWeights.Values[edgeIndex] >= 0.5f
                                                     : _selection.IsSelected(usesPoints ? pointId : edge.Face0);
        }
    }

    /// <summary>
    /// Bevels only the edges in <see cref="_beveledPairs"/>. A face corner between a beveled and an untouched edge slides
    /// along the untouched one, so that edge gets shorter and no strip. Where bevels end, the faces in between lose
    /// their corner or take the profile into their outline. A bevel whose edge continues straight on tapers to a point.
    /// </summary>
    private void BuildSelectedEdges(Geometry mesh, Settings settings, CancellationToken token)
    {
        var edges = mesh.Edges;
        if (_isEdgeBeveled.Length < edges.Edges.Length)
            _isEdgeBeveled = new bool[edges.Edges.Length];

        for (var edgeIndex = 0; edgeIndex < edges.Edges.Length; edgeIndex++)
        {
            var edge = edges.Edges[edgeIndex];
            _isEdgeBeveled[edgeIndex] = edge.Face1 >= 0 && _beveledPairs.Contains((edge.PointA, edge.PointB));
        }

        CollectFans(mesh);
        ComputeSelectedCornerVelocities(mesh);
        LimitPointWidths(mesh, settings.Width);
        token.ThrowIfCancellationRequested();
        _asyncComputation.ReportProgress(0.3f);

        var edgeRings = new Dictionary<(int EdgeIndex, int PointId), int[]>();
        _ringsByEnds.Clear();
        PlaceCorners(mesh, settings, edgeRings);
        _asyncComputation.ReportProgress(0.5f);

        for (var faceIndex = 0; faceIndex < mesh.PrimitiveCount; faceIndex++)
        {
            for (var c = mesh.PrimitiveVertexOffsets[faceIndex]; c < mesh.PrimitiveVertexOffsets[faceIndex + 1]; c++)
            {
                if (_pointsBefore[c] >= 0)
                    _polygon.Add(_pointsBefore[c]);

                if (_cornerProfiles.TryGetValue(c, out var profile))
                {
                    var isForward = profile[0] == _pointsBefore[c];
                    for (var s = 1; s < profile.Length - 1; s++)
                        _polygon.Add(profile[isForward ? s : profile.Length - 1 - s]);
                }

                if (_insetPointIds[c] >= 0)
                    _polygon.Add(_insetPointIds[c]);

                if (_pointsAfter[c] >= 0)
                    _polygon.Add(_pointsAfter[c]);
            }

            _currentSourceFace = faceIndex;
            for (var index = 0; index < _polygon.Count; index++)
                _polygonNormals.Add(_faceNormals[faceIndex]);

            AddPolygon(_polygon);
        }

        _insetFaceCount = _outFaceSources.Count;

        for (var edgeIndex = 0; edgeIndex < edges.Edges.Length; edgeIndex++)
        {
            if (!_isEdgeBeveled[edgeIndex])
                continue;

            var edge = edges.Edges[edgeIndex];
            if (edgeRings.TryGetValue((edgeIndex, edge.PointA), out var ringA) && edgeRings.TryGetValue((edgeIndex, edge.PointB), out var ringB))
                AddEdgeStrip(mesh, edge, ringA, ringB, settings.Segments);
        }

        token.ThrowIfCancellationRequested();
        _asyncComputation.ReportProgress(0.7f);
        CollectPointFirstFaces(mesh);
        CloseSelectedCorners(mesh, settings, edgeRings);
    }

    /// <summary>
    /// Collects the corners around each point in the order a hole at that point is filled: each corner is left through
    /// the edge leading to the point. Open fans at borders start at the border; a point where surfaces only touch has
    /// several fans.
    /// </summary>
    private void CollectFans(Geometry mesh)
    {
        var edges = mesh.Edges;
        var cornerCount = mesh.VertexCount;
        _fans.Clear();
        _fanCorners.Clear();
        _fanEdges.Clear();
        if (_cornerFaces.Length < cornerCount)
        {
            _cornerFaces = new int[cornerCount];
            _isCornerInFan = new bool[cornerCount];
        }

        Array.Clear(_isCornerInFan, 0, cornerCount);
        for (var faceIndex = 0; faceIndex < mesh.PrimitiveCount; faceIndex++)
        {
            for (var c = mesh.PrimitiveVertexOffsets[faceIndex]; c < mesh.PrimitiveVertexOffsets[faceIndex + 1]; c++)
                _cornerFaces[c] = faceIndex;
        }

        for (var c = 0; c < cornerCount; c++)
        {
            if (edges.Edges[edges.CornerEdgeIndices[c]].Face1 < 0)
                CollectFan(mesh, c);
        }

        for (var c = 0; c < cornerCount; c++)
            CollectFan(mesh, c);
    }

    private void CollectFan(Geometry mesh, int firstCorner)
    {
        if (_isCornerInFan[firstCorner])
            return;

        var edges = mesh.Edges;
        var start = _fanCorners.Count;
        var corner = firstCorner;
        var isClosed = false;
        var hasBevel = false;
        while (true)
        {
            _isCornerInFan[corner] = true;
            _fanCorners.Add(corner);
            var edgeIndex = edges.CornerEdgeIndices[PreviousCorner(mesh, corner)];
            _fanEdges.Add(edgeIndex);
            hasBevel |= _isEdgeBeveled[edgeIndex];
            var edge = edges.Edges[edgeIndex];
            if (edge.Face1 < 0)
                break;

            // Consistently wound, the next face leaves the point along the edge this one arrives on
            var nextFace = edge.Face0 == _cornerFaces[corner] ? edge.Face1 : edge.Face0;
            var next = -1;
            for (var c = mesh.PrimitiveVertexOffsets[nextFace]; c < mesh.PrimitiveVertexOffsets[nextFace + 1]; c++)
            {
                if (edges.CornerEdgeIndices[c] == edgeIndex && mesh.VertexPoints[c] == mesh.VertexPoints[firstCorner])
                    next = c;
            }

            if (next == firstCorner)
            {
                isClosed = true;
                break;
            }

            if (next < 0 || _isCornerInFan[next])
                break;

            corner = next;
        }

        _fans.Add(new Fan(start, _fanCorners.Count - start, mesh.VertexPoints[firstCorner], isClosed, hasBevel));
    }

    private int PreviousCorner(Geometry mesh, int corner)
    {
        var face = _cornerFaces[corner];
        return corner == mesh.PrimitiveVertexOffsets[face] ? mesh.PrimitiveVertexOffsets[face + 1] - 1 : corner - 1;
    }

    private int NextCorner(Geometry mesh, int corner)
    {
        var face = _cornerFaces[corner];
        return corner + 1 == mesh.PrimitiveVertexOffsets[face + 1] ? mesh.PrimitiveVertexOffsets[face] : corner + 1;
    }

    /// <summary>Like <see cref="ComputeCornerVelocities"/>, but only beveled edges move inward.</summary>
    private void ComputeSelectedCornerVelocities(Geometry mesh)
    {
        ComputeCornerVelocities(mesh);
        var edges = mesh.Edges;
        var positions = mesh.Positions;
        for (var c = 0; c < mesh.VertexCount; c++)
        {
            var previous = PreviousCorner(mesh, c);
            var isInBeveled = _isEdgeBeveled[edges.CornerEdgeIndices[previous]];
            var isOutBeveled = _isEdgeBeveled[edges.CornerEdgeIndices[c]];
            if (isInBeveled && isOutBeveled)
                continue;

            _cornerVelocities[c] = Vector3.Zero;
            if (!isInBeveled && !isOutBeveled)
                continue;

            var p = positions[mesh.VertexPoints[c]];
            var previousPosition = positions[mesh.VertexPoints[previous]];
            var nextPosition = positions[mesh.VertexPoints[NextCorner(mesh, c)]];
            var faceNormal = _faceNormals[_cornerFaces[c]];
            var inward = isInBeveled
                             ? StraightSkeletonInset.EdgeInwardNormal(previousPosition, p, faceNormal)
                             : StraightSkeletonInset.EdgeInwardNormal(p, nextPosition, faceNormal);
            var untouched = (isInBeveled ? nextPosition : previousPosition) - p;
            var length = untouched.Length();
            if (length < 1e-12f)
                continue;

            // At a concave corner the untouched edge is extended into the face, which makes the speed negative
            untouched /= length;
            var speed = Vector3.Dot(inward, untouched);
            if (MathF.Abs(speed) > MinSlideSine)
                _cornerVelocities[c] = untouched / speed;
        }
    }

    /// <summary>
    /// Creates the point of every corner and the profiles of the beveled edges, and decides which points neighbouring
    /// faces add to their outline because the other side of an untouched edge ends elsewhere.
    /// </summary>
    private void PlaceCorners(Geometry mesh, Settings settings, Dictionary<(int, int), int[]> edgeRings)
    {
        if (_pointsBefore.Length < mesh.VertexCount)
        {
            _pointsBefore = new int[mesh.VertexCount];
            _pointsAfter = new int[mesh.VertexCount];
        }

        if (_keptPoints.Length < mesh.PointCount)
            _keptPoints = new int[mesh.PointCount];

        Array.Fill(_pointsBefore, -1, 0, mesh.VertexCount);
        Array.Fill(_pointsAfter, -1, 0, mesh.VertexCount);
        Array.Fill(_keptPoints, -1, 0, mesh.PointCount);
        _cornerProfiles.Clear();
        _cutPoints.Clear();
        if (_outlinePoints.Count > 0)
            BevelOutlineCorners(mesh, settings);

        foreach (var fan in _fans)
        {
            // Already replaced by a profile. Such a corner has no neighbours, so it is the whole fan.
            if (_cornerProfiles.ContainsKey(_fanCorners[fan.Start]))
                continue;

            _currentSourcePoint = fan.PointId;
            for (var index = 0; index < fan.Count; index++)
                PlaceCorner(mesh, fan, index, settings.Width);

            if (!fan.HasBevel)
                continue;

            for (var index = 0; index < fan.Count; index++)
            {
                if (!fan.HasCrossing(index))
                    continue;

                var edgeIndex = _fanEdges[fan.Start + index];
                var corner = _fanCorners[fan.Start + index];
                var nextCorner = _fanCorners[fan.Start + (index + 1) % fan.Count];
                if (_isEdgeBeveled[edgeIndex])
                {
                    var edge = mesh.Edges.Edges[edgeIndex];
                    var isForward = edge.Face0 == _cornerFaces[corner];
                    var endsHere = !IsBetweenBevels(mesh, corner) && !IsBetweenBevels(mesh, nextCorner);
                    BuildEndRing(mesh, edge, fan.PointId, settings.Segments, settings.Roundness, edgeRings, edgeIndex,
                                 _insetPointIds[isForward ? corner : nextCorner], _insetPointIds[isForward ? nextCorner : corner], endsHere);
                    continue;
                }

                // Both sides end on the line of the untouched edge; the side reaching further takes in the other's point
                var distance = GetDistanceAlongEdge(mesh, edgeIndex, fan.PointId, _insetPointIds[corner]);
                var nextDistance = GetDistanceAlongEdge(mesh, edgeIndex, fan.PointId, _insetPointIds[nextCorner]);
                if (_insetPointIds[corner] == _insetPointIds[nextCorner])
                    continue;

                if (nextDistance > distance)
                    _pointsBefore[corner] = _insetPointIds[nextCorner];
                else
                    _pointsAfter[nextCorner] = _insetPointIds[corner];
            }

            CutUntouchedCorners(mesh, fan, edgeRings);
        }
    }

    /// <summary>
    /// Replaces the corners between two border edges by the bevel profile. Both ends of the profile are equally far from
    /// the corner, at most half of the shorter edge, so neighbouring profiles can meet but not cross.
    /// </summary>
    private void BevelOutlineCorners(Geometry mesh, Settings settings)
    {
        var segments = settings.Segments;
        var weldDistance = settings.Width * SlideWeldFactor;
        var minStraightCos = MathF.Cos(settings.FlatAngle * MathF.PI / 180f);
        for (var faceIndex = 0; faceIndex < mesh.PrimitiveCount; faceIndex++)
        {
            var start = mesh.PrimitiveVertexOffsets[faceIndex];
            var end = mesh.PrimitiveVertexOffsets[faceIndex + 1];
            for (var c = start; c < end; c++)
            {
                var pointId = mesh.VertexPoints[c];
                var previous = PreviousCorner(mesh, c);
                var next = NextCorner(mesh, c);
                if (!_outlinePoints.Contains(pointId) || !IsBorder(c) || !IsBorder(previous))
                    continue;

                var p = mesh.Positions[pointId];
                var toPrevious = mesh.Positions[mesh.VertexPoints[previous]] - p;
                var toNext = mesh.Positions[mesh.VertexPoints[next]] - p;
                var previousLength = toPrevious.Length();
                var nextLength = toNext.Length();
                if (previousLength < 1e-12f || nextLength < 1e-12f)
                    continue;

                toPrevious /= previousLength;
                toNext /= nextLength;
                if (-Vector3.Dot(toPrevious, toNext) >= minStraightCos)
                    continue;

                var distance = MathF.Min(settings.Width, 0.5f * MathF.Min(previousLength, nextLength));
                var profileStart = p + toPrevious * distance;
                var profileEnd = p + toNext * distance;

                // As a rational bezier with this weight at the corner, the profile is an exact circular arc
                var cornerWeight = 0.5f * Vector3.Distance(toPrevious, toNext);
                var normal = _faceNormals[faceIndex];
                var profile = new int[segments + 1];
                _currentSourcePoint = pointId;
                profile[0] = c > start && _cornerProfiles.TryGetValue(previous, out var previousProfile) && IsNear(previousProfile[segments], profileStart)
                                 ? previousProfile[segments]
                                 : AddPoint(profileStart, normal);
                for (var s = 1; s < segments; s++)
                {
                    var f = (float)s / segments;
                    var startWeight = (1 - f) * (1 - f);
                    var middleWeight = 2 * f * (1 - f) * cornerWeight;
                    var endWeight = f * f;
                    var arc = (profileStart * startWeight + p * middleWeight + profileEnd * endWeight) / (startWeight + middleWeight + endWeight);
                    profile[s] = AddPoint(Vector3.Lerp(Vector3.Lerp(profileStart, profileEnd, f), arc, settings.Roundness), normal);
                }

                profile[segments] = next == start && _cornerProfiles.TryGetValue(next, out var nextProfile) && IsNear(nextProfile[0], profileEnd)
                                        ? nextProfile[0]
                                        : AddPoint(profileEnd, normal);

                _cornerProfiles[c] = profile;
                _pointsBefore[c] = profile[0];
                _pointsAfter[c] = profile[segments];
                _insetPointIds[c] = -1;
            }
        }

        return;

        bool IsBorder(int corner) => mesh.Edges.Edges[mesh.Edges.CornerEdgeIndices[corner]].Face1 < 0;

        bool IsNear(int pointId, Vector3 position) => Vector3.DistanceSquared(_outPositions[pointId], position) < weldDistance * weldDistance;
    }

    private void PlaceCorner(Geometry mesh, Fan fan, int index, float width)
    {
        var corner = _fanCorners[fan.Start + index];
        var normal = _faceNormals[_cornerFaces[corner]];
        var offset = _cornerVelocities[corner] * _pointWidths[fan.PointId];
        if (offset.LengthSquared() < 1e-14f)
        {
            if (_keptPoints[fan.PointId] < 0)
                _keptPoints[fan.PointId] = AddPoint(mesh.Positions[fan.PointId], normal);

            _insetPointIds[corner] = _keptPoints[fan.PointId];
            return;
        }

        // Two faces sliding equally far along their common untouched edge share the point, also across the slit of a keyhole
        var position = mesh.Positions[fan.PointId] + offset;
        var weldDistance = width * SlideWeldFactor;
        var neighbour = -1;
        if (index > 0 && !_isEdgeBeveled[_fanEdges[fan.Start + index - 1]])
            neighbour = _insetPointIds[_fanCorners[fan.Start + index - 1]];

        if (index > 1 && index == fan.Count - 1 && !_isEdgeBeveled[_fanEdges[fan.Start + index]] && !IsNear(neighbour))
            neighbour = _insetPointIds[_fanCorners[fan.Start]];

        if (IsNear(neighbour))
        {
            _insetPointIds[corner] = neighbour;
            var sum = _outNormals[neighbour] + normal;
            if (sum.LengthSquared() > 1e-10f)
                _outNormals[neighbour] = Vector3.Normalize(sum);

            return;
        }

        _insetPointIds[corner] = AddPoint(position, normal);
        return;

        bool IsNear(int pointId) => pointId >= 0 && Vector3.DistanceSquared(_outPositions[pointId], position) < weldDistance * weldDistance;
    }

    private bool IsBetweenBevels(Geometry mesh, int corner)
    {
        var cornerEdges = mesh.Edges.CornerEdgeIndices;
        return _isEdgeBeveled[cornerEdges[corner]] && _isEdgeBeveled[cornerEdges[PreviousCorner(mesh, corner)]];
    }

    private bool IsUntouched(Geometry mesh, int corner)
    {
        var cornerEdges = mesh.Edges.CornerEdgeIndices;
        return !_isEdgeBeveled[cornerEdges[corner]] && !_isEdgeBeveled[cornerEdges[PreviousCorner(mesh, corner)]];
    }

    private static Vector3 GetEdgeDirection(Geometry mesh, int edgeIndex, int fromPoint, out float length)
    {
        var edge = mesh.Edges.Edges[edgeIndex];
        var direction = mesh.Positions[edge.PointA == fromPoint ? edge.PointB : edge.PointA] - mesh.Positions[fromPoint];
        length = direction.Length();
        return length > 1e-12f ? direction / length : Vector3.Zero;
    }

    private float GetDistanceAlongEdge(Geometry mesh, int edgeIndex, int fromPoint, int outPoint)
    {
        return Vector3.Dot(_outPositions[outPoint] - mesh.Positions[fromPoint], GetEdgeDirection(mesh, edgeIndex, fromPoint, out _));
    }

    /// <summary>
    /// Where a bevel ends, the faces between its two sides still reach the original point. They are cut back to the line
    /// between the sides. If it is a single face, its corner becomes the bevel profile instead.
    /// </summary>
    private void CutUntouchedCorners(Geometry mesh, Fan fan, Dictionary<(int, int), int[]> edgeRings)
    {
        for (var index = 0; index < fan.Count; index++)
        {
            // A run of untouched corners starts after a corner that has moved
            var first = (index + 1) % fan.Count;
            if (!fan.HasCrossing(index) || IsUntouched(mesh, _fanCorners[fan.Start + index]) || !IsUntouched(mesh, _fanCorners[fan.Start + first]))
                continue;

            var count = 1;
            var isEnclosed = true;
            while (true)
            {
                var last = (first + count - 1) % fan.Count;
                if (!fan.HasCrossing(last))
                {
                    isEnclosed = false;
                    break;
                }

                if (!IsUntouched(mesh, _fanCorners[fan.Start + (last + 1) % fan.Count]))
                    break;

                count++;
            }

            if (isEnclosed)
                TryCutRun(mesh, fan, index, first, count, edgeRings);
        }
    }

    private void TryCutRun(Geometry mesh, Fan fan, int before, int first, int count, Dictionary<(int, int), int[]> edgeRings)
    {
        var last = (first + count - 1) % fan.Count;
        var startPoint = _insetPointIds[_fanCorners[fan.Start + before]];
        var endPoint = _insetPointIds[_fanCorners[fan.Start + (last + 1) % fan.Count]];
        if (GetDistanceAlongEdge(mesh, _fanEdges[fan.Start + before], fan.PointId, startPoint) <= 1e-7f
            || GetDistanceAlongEdge(mesh, _fanEdges[fan.Start + last], fan.PointId, endPoint) <= 1e-7f)
            return;

        // The edges within the run are cut by a plane through both sides, upright on the faces
        var p = mesh.Positions[fan.PointId];
        var normal = Vector3.Zero;
        for (var step = 0; step < count; step++)
            normal += _faceNormals[_cornerFaces[_fanCorners[fan.Start + (first + step) % fan.Count]]];

        var planeNormal = Vector3.Cross(_outPositions[endPoint] - _outPositions[startPoint], normal);
        var planeDistance = Vector3.Dot(_outPositions[startPoint] - p, planeNormal);
        for (var step = 0; step < count - 1; step++)
        {
            var direction = GetEdgeDirection(mesh, _fanEdges[fan.Start + (first + step) % fan.Count], fan.PointId, out _);
            if (planeDistance * Vector3.Dot(direction, planeNormal) <= 1e-14f)
                return;
        }

        var cut = startPoint;
        _cutPoints[(fan.PointId, _fanEdges[fan.Start + before])] = startPoint;
        for (var step = 0; step < count; step++)
        {
            var position = (first + step) % fan.Count;
            var corner = _fanCorners[fan.Start + position];
            var edgeIndex = _fanEdges[fan.Start + position];

            // The outline arrives on the edge towards the next corner of the fan and leaves on the one before
            _pointsAfter[corner] = cut;
            if (step == count - 1)
            {
                cut = endPoint;
            }
            else
            {
                var direction = GetEdgeDirection(mesh, edgeIndex, fan.PointId, out var length);
                var distance = MathF.Min(planeDistance / Vector3.Dot(direction, planeNormal), length * MaxShareOfDistance);
                cut = AddPoint(p + direction * distance, _faceNormals[_cornerFaces[corner]]);
            }

            _pointsBefore[corner] = cut;
            _insetPointIds[corner] = -1;
            _cutPoints[(fan.PointId, edgeIndex)] = cut;
        }

        // The neighbours no longer meet the original point there
        var startCorner = _fanCorners[fan.Start + before];
        var endCorner = _fanCorners[fan.Start + (last + 1) % fan.Count];
        _pointsBefore[startCorner] = -1;
        _pointsAfter[endCorner] = -1;

        if (count == 1 && fan is { Count: 3, IsClosed: true } && edgeRings.TryGetValue((_fanEdges[fan.Start + (last + 1) % fan.Count], fan.PointId), out var ring))
            _cornerProfiles[_fanCorners[fan.Start + first]] = ring;
    }

    /// <summary>Fills what is left open around the points of beveled edges.</summary>
    private void CloseSelectedCorners(Geometry mesh, Settings settings, Dictionary<(int, int), int[]> edgeRings)
    {
        var loop = new List<int>();
        foreach (var fan in _fans)
        {
            if (!fan.HasBevel)
                continue;

            // At a border between two faces, the profile itself is the new border
            if (fan is { IsClosed: false, Count: 2 })
                continue;

            loop.Clear();
            var bevelCount = 0;
            var takesProfile = false;
            var firstUntouched = -1;
            int[] firstRing = null;
            int[] secondRing = null;
            var isFirstForward = false;
            var isSecondForward = false;
            for (var index = 0; index < fan.Count; index++)
            {
                var corner = _fanCorners[fan.Start + index];
                takesProfile |= _cornerProfiles.ContainsKey(corner);
                if (_insetPointIds[corner] >= 0)
                    loop.Add(_insetPointIds[corner]);

                if (!fan.HasCrossing(index))
                    continue;

                var edgeIndex = _fanEdges[fan.Start + index];
                if (_isEdgeBeveled[edgeIndex])
                {
                    bevelCount++;
                    var ring = edgeRings[(edgeIndex, fan.PointId)];
                    var isForward = mesh.Edges.Edges[edgeIndex].Face0 == _cornerFaces[corner];
                    if (bevelCount == 1)
                        (firstRing, isFirstForward) = (ring, isForward);
                    else
                        (secondRing, isSecondForward) = (ring, isForward);

                    for (var s = 1; s < settings.Segments; s++)
                        loop.Add(ring[isForward ? s : settings.Segments - s]);
                }
                else if (_cutPoints.TryGetValue((fan.PointId, edgeIndex), out var cut))
                {
                    loop.Add(cut);
                }

                if (IsUntouched(mesh, corner))
                    firstUntouched = loop[^1];
            }

            RemoveSpikes(loop);
            if (takesProfile || loop.Count < 3)
                continue;

            SetCornerSource(fan.PointId);
            if (bevelCount == 2 && TryConnectProfiles(loop.Count, firstRing, isFirstForward, secondRing, isSecondForward))
                continue;


            // If an edge stays untouched there is only a thin gap to fill. The bulge of a chamfer's corner patch would stick
            // out of it, and the sphere of a round corner doesn't fit it.
            var hasUntouchedEdge = bevelCount < fan.Count;
            var isFlat = bevelCount == 1 || (settings.Segments == 1 && hasUntouchedEdge);
            if (!isFlat)
            {
                CloseCorner(loop, mesh.Positions[fan.PointId], settings.Segments, settings.Roundness, settings.RoundCorners && !hasUntouchedEdge);
                continue;
            }

            // The face starts opposite of the profile because fans are triangulated from there.
            var start = Math.Max(0, loop.IndexOf(firstUntouched));
            var normal = Vector3.Zero;
            for (var index = 0; index < loop.Count; index++)
            {
                _polygon.Add(loop[(start + index) % loop.Count]);
                normal += NewellTerm(_outPositions[loop[index]], _outPositions[loop[(index + 1) % loop.Count]]);
            }

            normal = normal.LengthSquared() > 1e-20f ? Vector3.Normalize(normal) : Vector3.UnitY;
            for (var index = 0; index < loop.Count; index++)
                _polygonNormals.Add(normal);

            AddPolygon(_polygon);
        }
    }

    /// <summary>Where two bevels meet, closes the thin gap between their profiles with a strip.</summary>
    /// <returns>False if there is more between the profiles than their own ends.</returns>
    private bool TryConnectProfiles(int gapPointCount, int[] ringA, bool isForwardA, int[] ringB, bool isForwardB)
    {
        // Around the gap the profiles run in opposite directions
        var segments = ringA.Length - 1;
        var expectedCount = 2 * segments;
        if (GetA(0) != GetB(0))
            expectedCount++;

        if (GetA(segments) != GetB(segments))
            expectedCount++;

        if (gapPointCount != expectedCount)
            return false;

        for (var s = 0; s < segments; s++)
        {
            _polygon.Add(GetA(s));
            _polygon.Add(GetA(s + 1));
            _polygon.Add(GetB(s + 1));
            _polygon.Add(GetB(s));
            AddPolygon(_polygon);
        }

        return true;

        int GetA(int s) => ringA[isForwardA ? s : segments - s];
        int GetB(int s) => ringB[isForwardB ? segments - s : s];
    }

    /** Drops repeated points and there-and-back steps, which remain where two profiles are the same. */
    private static void RemoveSpikes(List<int> loop)
    {
        var index = 0;
        var unchangedCount = 0;
        while (loop.Count > 1 && unchangedCount < loop.Count)
        {
            index %= loop.Count;
            var next = (index + 1) % loop.Count;
            var afterNext = (index + 2) % loop.Count;
            if (loop[index] == loop[next])
            {
                loop.RemoveAt(next);
                unchangedCount = 0;
            }
            else if (loop.Count > 2 && loop[index] == loop[afterNext])
            {
                loop.RemoveAt(Math.Max(next, afterNext));
                loop.RemoveAt(Math.Min(next, afterNext));
                unchangedCount = 0;
            }
            else
            {
                index++;
                unchangedCount++;
            }
        }
    }

    /// <summary>The corners around a point, with the edge each one is left through.</summary>
    private readonly record struct Fan(int Start, int Count, int PointId, bool IsClosed, bool HasBevel)
    {
        /** Whether the edge after this corner leads to another corner of the fan. */
        public bool HasCrossing(int index) => IsClosed || index < Count - 1;
    }

    /// <summary>
    /// Merges faces that meet at less than the flat angle into single polygons and drops points that only
    /// split a straight edge, so flat edges get no bevel strip. A region whose outline is not one simple
    /// convex loop (a hole, a pinched or concave corner) keeps its faces. If the bevel is limited to
    /// <see cref="_beveledPairs"/>, only regions touching a beveled edge or outline are merged, and the pairs are updated.
    /// </summary>
    private Geometry MergeFlatFaces(Geometry source, float flatAngleDegrees, bool isLimited)
    {
        var faceCount = source.PrimitiveCount;
        var offsets = source.PrimitiveVertexOffsets;
        var cornerPoints = source.VertexPoints;
        var positions = source.Positions;
        var edges = source.Edges;
        var minCos = MathF.Cos(flatAngleDegrees * MathF.PI / 180f);
        ComputeFaceNormals(source, ref _faceNormals);

        var parent = new int[faceCount];
        for (var faceIndex = 0; faceIndex < faceCount; faceIndex++)
        {
            parent[faceIndex] = faceIndex;
        }

        foreach (var edge in edges.Edges)
        {
            if (edge.Face1 >= 0 && Vector3.Dot(_faceNormals[edge.Face0], _faceNormals[edge.Face1]) >= minCos)
                Union(parent, edge.Face0, edge.Face1);
        }

        // Faces grouped by region (counting sort on the root)
        var regionStart = new int[faceCount + 1];
        for (var faceIndex = 0; faceIndex < faceCount; faceIndex++)
        {
            regionStart[Find(parent, faceIndex) + 1]++;
        }

        for (var i = 0; i < faceCount; i++)
        {
            regionStart[i + 1] += regionStart[i];
        }

        var members = new int[faceCount];
        var fill = (int[])regionStart.Clone();
        for (var faceIndex = 0; faceIndex < faceCount; faceIndex++)
        {
            members[fill[Find(parent, faceIndex)]++] = faceIndex;
        }

        var mergedOffsets = new List<int>(faceCount + 1) { 0 };
        var mergedCorners = new List<int>(cornerPoints.Length);
        var regionStates = new byte[faceCount]; // 0 undecided, 1 merged, 2 kept as is
        var nextPoint = new Dictionary<int, int>();
        var loop = new List<int>();
        var changed = false;
        if (isLimited)
        {
            var isPointBeveled = new bool[positions.Length];
            foreach (var (a, b) in _beveledPairs)
            {
                isPointBeveled[a] = true;
                isPointBeveled[b] = true;
            }

            foreach (var pointId in _outlinePoints)
                isPointBeveled[pointId] = true;

            Array.Fill(regionStates, (byte)2);
            for (var faceIndex = 0; faceIndex < faceCount; faceIndex++)
            {
                for (var c = offsets[faceIndex]; c < offsets[faceIndex + 1]; c++)
                {
                    if (isPointBeveled[cornerPoints[c]])
                        regionStates[Find(parent, faceIndex)] = 0;
                }
            }
        }

        for (var faceIndex = 0; faceIndex < faceCount; faceIndex++)
        {
            var root = Find(parent, faceIndex);
            var regionSize = regionStart[root + 1] - regionStart[root];
            if (regionSize > 1 && regionStates[root] == 0)
            {
                regionStates[root] = TryTraceRegionOutline(source, parent, root, members, regionStart, nextPoint, loop)
                                     && IsConvex(loop, positions, _faceNormals[faceIndex])
                                         ? (byte)1
                                         : (byte)2;
                if (regionStates[root] == 1)
                {
                    mergedCorners.AddRange(loop);
                    mergedOffsets.Add(mergedCorners.Count);
                    _meshFaceSources.Add(faceIndex);
                    changed = true;
                }
            }

            if (regionSize > 1 && regionStates[root] == 1)
                continue;

            for (var c = offsets[faceIndex]; c < offsets[faceIndex + 1]; c++)
            {
                mergedCorners.Add(cornerPoints[c]);
            }

            mergedOffsets.Add(mergedCorners.Count);
            _meshFaceSources.Add(faceIndex);
        }

        var merged = new Geometry
                         {
                             Positions = positions,
                             PrimitiveVertexOffsets = mergedOffsets.ToArray(),
                             VertexPoints = mergedCorners.ToArray(),
                             Parts = [],
                         };
        merged.SetAllPrimitiveKinds(PrimitiveKinds.Polygon);

        // A point with only two edges that continue each other in a straight line splits nothing visible
        var pointEdgeCounts = new int[positions.Length];
        foreach (var edge in merged.Edges.Edges)
        {
            pointEdgeCounts[edge.PointA]++;
            pointEdgeCounts[edge.PointB]++;
        }

        var reducedOffsets = new List<int>(mergedOffsets.Count) { 0 };
        var reducedCorners = new List<int>(mergedCorners.Count);
        var reducedPairs = new List<(int, int)>();
        var isEdgeAfterBeveled = new List<bool>();
        for (var faceIndex = 0; faceIndex < merged.PrimitiveCount; faceIndex++)
        {
            var start = merged.PrimitiveVertexOffsets[faceIndex];
            var end = merged.PrimitiveVertexOffsets[faceIndex + 1];
            var faceStart = reducedCorners.Count;
            isEdgeAfterBeveled.Clear();
            for (var c = start; c < end; c++)
            {
                var pointId = merged.VertexPoints[c];
                var previousId = merged.VertexPoints[c == start ? end - 1 : c - 1];
                var nextId = merged.VertexPoints[c + 1 == end ? start : c + 1];
                var isNextBeveled = isLimited && IsPairBeveled(pointId, nextId);

                // A point where the bevel starts or ends stays
                if (pointEdgeCounts[pointId] == 2 && (!isLimited || isNextBeveled == IsPairBeveled(previousId, pointId)))
                {
                    var previous = positions[previousId];
                    var next = positions[nextId];
                    var p = positions[pointId];
                    var toPoint = p - previous;
                    var fromPoint = next - p;
                    var lengths = toPoint.Length() * fromPoint.Length();
                    if (lengths > 1e-20f && Vector3.Dot(toPoint, fromPoint) >= minCos * lengths)
                        continue;
                }

                reducedCorners.Add(pointId);
                isEdgeAfterBeveled.Add(isNextBeveled);
            }

            if (reducedCorners.Count - faceStart < 3)
            {
                // Degenerate leftover - keep the face as it was
                reducedCorners.RemoveRange(faceStart, reducedCorners.Count - faceStart);
                for (var c = start; c < end; c++)
                {
                    reducedCorners.Add(merged.VertexPoints[c]);
                }
            }
            else if (isLimited)
            {
                // Edges that swallowed points in between are new pairs
                for (var index = 0; index < isEdgeAfterBeveled.Count; index++)
                {
                    if (!isEdgeAfterBeveled[index])
                        continue;

                    var a = reducedCorners[faceStart + index];
                    var b = reducedCorners[faceStart + (index + 1) % isEdgeAfterBeveled.Count];
                    reducedPairs.Add((Math.Min(a, b), Math.Max(a, b)));
                }
            }

            changed |= reducedCorners.Count - faceStart != end - start;
            reducedOffsets.Add(reducedCorners.Count);
        }

        if (!changed)
            return source;

        foreach (var pair in reducedPairs)
            _beveledPairs.Add(pair);

        merged.PrimitiveVertexOffsets = reducedOffsets.ToArray();
        merged.VertexPoints = reducedCorners.ToArray();
        merged.SetAllPrimitiveKinds(PrimitiveKinds.Polygon);
        merged.InvalidateTopologyCaches();
        return merged;
    }

    private bool IsPairBeveled(int a, int b) => _beveledPairs.Contains((Math.Min(a, b), Math.Max(a, b)));

    /// <summary>Chains the outline edges of a flat region into one loop; false if it isn't a single simple loop.</summary>
    private static bool TryTraceRegionOutline(Geometry source, int[] parent, int root, int[] members, int[] regionStart,
                                              Dictionary<int, int> nextPoint, List<int> loop)
    {
        var edges = source.Edges;
        var offsets = source.PrimitiveVertexOffsets;
        var cornerPoints = source.VertexPoints;
        nextPoint.Clear();
        loop.Clear();
        var firstPoint = -1;

        for (var m = regionStart[root]; m < regionStart[root + 1]; m++)
        {
            var faceIndex = members[m];
            var start = offsets[faceIndex];
            var end = offsets[faceIndex + 1];
            for (var c = start; c < end; c++)
            {
                var edge = edges.Edges[edges.CornerEdgeIndices[c]];
                var otherFace = edge.Face0 == faceIndex ? edge.Face1 : edge.Face0;
                if (otherFace >= 0 && Find(parent, otherFace) == root)
                    continue;

                var from = cornerPoints[c];
                if (!nextPoint.TryAdd(from, cornerPoints[c + 1 == end ? start : c + 1]))
                    return false; // pinched: the outline passes a point twice

                if (firstPoint < 0)
                    firstPoint = from;
            }
        }

        if (firstPoint < 0)
            return false;

        var current = firstPoint;
        do
        {
            loop.Add(current);
            if (!nextPoint.TryGetValue(current, out current) || loop.Count > nextPoint.Count)
                return false;
        }
        while (current != firstPoint);

        return loop.Count == nextPoint.Count && loop.Count >= 3;
    }

    /** Polygons are fan triangulated downstream, so a merged face must not turn the wrong way anywhere (straight runs are fine). */
    private static bool IsConvex(List<int> loop, Vector3[] positions, Vector3 normal)
    {
        for (var i = 0; i < loop.Count; i++)
        {
            var previous = positions[loop[i == 0 ? loop.Count - 1 : i - 1]];
            var p = positions[loop[i]];
            var next = positions[loop[(i + 1) % loop.Count]];
            var toPoint = p - previous;
            var fromPoint = next - p;
            if (Vector3.Dot(Vector3.Cross(toPoint, fromPoint), normal) < -1e-4f * toPoint.Length() * fromPoint.Length())
                return false;
        }

        return true;
    }

    /// <summary>
    /// Moves every corner inward along its miter with a width limited per point: a corner uses at most
    /// <see cref="MaxShareOfDistance"/> of each adjacent edge and of its distance to the other edges of
    /// the face, so short edges and thin faces only narrow the bevel around them.
    /// </summary>
    private void InsetFast(Geometry mesh, float width)
    {
        ComputeCornerVelocities(mesh);
        LimitPointWidths(mesh, width);
        for (var faceIndex = 0; faceIndex < mesh.PrimitiveCount; faceIndex++)
        {
            for (var c = mesh.PrimitiveVertexOffsets[faceIndex]; c < mesh.PrimitiveVertexOffsets[faceIndex + 1]; c++)
            {
                var pointId = mesh.VertexPoints[c];
                _currentSourcePoint = pointId;
                _insetPointIds[c] = AddPoint(mesh.Positions[pointId] + _cornerVelocities[c] * _pointWidths[pointId], _faceNormals[faceIndex]);
            }
        }
    }

    private void LimitPointWidths(Geometry mesh, float width)
    {
        var positions = mesh.Positions;
        var offsets = mesh.PrimitiveVertexOffsets;
        var cornerPoints = mesh.VertexPoints;
        if (_pointWidths.Length != positions.Length)
            _pointWidths = new float[positions.Length];
        Array.Fill(_pointWidths, width);

        for (var faceIndex = 0; faceIndex < mesh.PrimitiveCount; faceIndex++)
        {
            var start = offsets[faceIndex];
            var end = offsets[faceIndex + 1];
            for (var c = start; c < end; c++)
            {
                var next = c + 1 == end ? start : c + 1;
                var pointId = cornerPoints[c];
                var p = positions[pointId];
                var edge = positions[cornerPoints[next]] - p;
                var length = edge.Length();
                if (length > 1e-12f)
                {
                    var direction = edge / length;
                    LimitPointWidth(pointId, length, Vector3.Dot(_cornerVelocities[c], direction));
                    LimitPointWidth(cornerPoints[next], length, -Vector3.Dot(_cornerVelocities[next], direction));
                }

                var speed = _cornerVelocities[c].Length();
                for (var other = start; other < end; other++)
                {
                    var otherNext = other + 1 == end ? start : other + 1;
                    if (other == c || otherNext == c)
                        continue;

                    var distance = DistanceToSegment(p, positions[cornerPoints[other]], positions[cornerPoints[otherNext]]);
                    LimitPointWidth(pointId, distance, speed);
                }
            }
        }
    }

    /** Caps a point's width so moving at <paramref name="speed"/> toward something uses at most its share of the distance. */
    private void LimitPointWidth(int pointId, float distance, float speed)
    {
        if (speed > 1e-6f)
            _pointWidths[pointId] = MathF.Min(_pointWidths[pointId], MaxShareOfDistance * distance / speed);
    }

    /// <summary>
    /// Insets every face with its straight skeleton: all edges move inward at the same speed, and an edge
    /// that shrinks to nothing is removed and its two corners merge into one inset point. A face that
    /// collapses before the full width stops there. Split events are not computed: a concave face stops
    /// short of the width where a concave corner would reach another edge.
    /// </summary>
    private void InsetBySkeleton(Geometry mesh, float width, CancellationToken token)
    {
        var positions = mesh.Positions;
        var offsets = mesh.PrimitiveVertexOffsets;
        var cornerPoints = mesh.VertexPoints;
        ComputeCornerVelocities(mesh);

        for (var faceIndex = 0; faceIndex < mesh.PrimitiveCount; faceIndex++)
        {
            if ((faceIndex & 255) == 0)
                token.ThrowIfCancellationRequested();

            var start = offsets[faceIndex];
            var end = offsets[faceIndex + 1];
            var count = end - start;
            var faceNormal = _faceNormals[faceIndex];

            _skeleton.Clear();
            _cornerSlots.Clear(); // a cancelled build can leave the previous face's slots behind
            if (_slotPointIds.Length < count)
                _slotPointIds = new int[count];

            for (var c = start; c < end; c++)
            {
                var previous = c == start ? end - 1 : c - 1;
                var next = c + 1 == end ? start : c + 1;
                var p = positions[cornerPoints[c]];
                _skeleton.Add(new StraightSkeletonInset.Vertex(p,
                                                               _cornerVelocities[c],
                                                               StraightSkeletonInset.EdgeInwardNormal(positions[cornerPoints[previous]], p, faceNormal),
                                                               StraightSkeletonInset.EdgeInwardNormal(p, positions[cornerPoints[next]], faceNormal),
                                                               c - start == 0 ? count - 1 : c - start - 1,
                                                               c - start + 1 == count ? 0 : c - start + 1));
                _cornerSlots.Add(c - start);
            }

            var limit = _skeleton.Limit(width, faceNormal, token);

            // Corners that arrive at the same spot (a face shrunk to a point or ridge) share one point
            var weldDistanceSq = MathF.Max(limit * CollapseWeldFactor, 1e-7f);
            weldDistanceSq *= weldDistanceSq;
            for (var slot = 0; slot < count; slot++)
            {
                var vertex = _skeleton[slot];
                _slotPointIds[slot] = -1;
                if (!vertex.Alive)
                    continue;

                var position = vertex.Origin + vertex.Velocity * limit;
                var previousSlot = _skeleton.ResolveSlot(vertex.Previous);
                if (previousSlot < slot && _slotPointIds[previousSlot] >= 0
                    && Vector3.DistanceSquared(_outPositions[_slotPointIds[previousSlot]], position) < weldDistanceSq)
                {
                    _slotPointIds[slot] = _slotPointIds[previousSlot];
                    continue;
                }

                _currentSourcePoint = cornerPoints[start + slot];
                _slotPointIds[slot] = AddPoint(position, faceNormal);
            }

            for (var local = 0; local < count; local++)
            {
                _insetPointIds[start + local] = _slotPointIds[_skeleton.ResolveSlot(_cornerSlots[local])];
            }
        }
    }

    /// <summary>Points along the bevel profile at one edge end, from Face0's inset point to Face1's.</summary>
    private int[] BuildEndRing(Geometry source, EdgeTopology.Edge edge, int endPointId,
                               int segments, float roundness,
                               Dictionary<(int, int), int[]> edgeRings, int edgeIndex)
    {
        return BuildEndRing(source, edge, endPointId, segments, roundness, edgeRings, edgeIndex,
                            _insetPointIds[FindCornerInFace(source, edge.Face0, endPointId)],
                            _insetPointIds[FindCornerInFace(source, edge.Face1, endPointId)],
                            endsHere: false);
    }

    /// <param name="endsHere">The bevel ends at this point: the profile bends around the point itself, so it lies in the end face.</param>
    private int[] BuildEndRing(Geometry source, EdgeTopology.Edge edge, int endPointId,
                               int segments, float roundness,
                               Dictionary<(int, int), int[]> edgeRings, int edgeIndex, int q0Id, int q1Id, bool endsHere)
    {
        var key = (edgeIndex, endPointId);
        if (edgeRings.TryGetValue(key, out var existing))
            return existing;

        _currentSourcePoint = endPointId;
        if (q0Id == q1Id)
        {
            // Tapered to a point
            var pointRing = new int[segments + 1];
            Array.Fill(pointRing, q0Id);
            edgeRings.Add(key, pointRing);
            return pointRing;
        }

        // An edge collapsed in both inset faces ends in the same points at both ends - share one ring
        var otherEnd = endPointId == edge.PointA ? edge.PointB : edge.PointA;
        if (edgeRings.TryGetValue((edgeIndex, otherEnd), out var otherRing) && otherRing[0] == q0Id && otherRing[segments] == q1Id)
        {
            edgeRings.Add(key, otherRing);
            return otherRing;
        }

        // A point with only two edges, both between the same two faces, gets no corner patch -
        // both edges must end in the same ring or a gap opens between them
        var endsKey = (endPointId, Math.Min(q0Id, q1Id), Math.Max(q0Id, q1Id));
        if (_ringsByEnds.TryGetValue(endsKey, out var sharedRing))
        {
            if (sharedRing[0] != q0Id)
            {
                sharedRing = (int[])sharedRing.Clone();
                Array.Reverse(sharedRing);
            }

            edgeRings.Add(key, sharedRing);
            return sharedRing;
        }

        var q0 = _outPositions[q0Id];
        var q1 = _outPositions[q1Id];

        // Control point: the original edge, inset along its own direction - the profile
        // bends around it. Projection of the midpoint onto the edge line.
        var edgeStart = source.Positions[edge.PointA];
        var edgeDir = source.Positions[edge.PointB] - edgeStart;
        var edgeLengthSq = edgeDir.LengthSquared();
        var mid = (q0 + q1) * 0.5f;
        var t = edgeLengthSq > 1e-10f ? Vector3.Dot(mid - edgeStart, edgeDir) / edgeLengthSq : 0;
        var control = endsHere ? source.Positions[endPointId] : edgeStart + edgeDir * t;

        var n0 = _faceNormals[edge.Face0];
        var n1 = _faceNormals[edge.Face1];
        var ring = new int[segments + 1];
        ring[0] = q0Id;
        ring[segments] = q1Id;
        for (var s = 1; s < segments; s++)
        {
            var f = (float)s / segments;
            var straight = Vector3.Lerp(q0, q1, f);
            var curvedA = Vector3.Lerp(q0, control, f);
            var curvedB = Vector3.Lerp(control, q1, f);
            var curved = Vector3.Lerp(curvedA, curvedB, f);
            var blended = Vector3.Lerp(n0, n1, f);
            var normal = blended.LengthSquared() > 1e-10f ? Vector3.Normalize(blended) : n0;
            ring[s] = AddPoint(Vector3.Lerp(straight, curved, roundness), normal);
        }

        edgeRings.Add(key, ring);
        _ringsByEnds.Add(endsKey, ring);
        return ring;
    }

    /// <summary>
    /// One patch per source point, closing the hole between the adjacent edge rings. Points joined by an
    /// edge that collapsed in both inset faces share a single patch, as a straight skeleton would.
    /// </summary>
    private void BuildCornerFans(Geometry source, Dictionary<(int, int), int[]> edgeRings, int segments, float roundness, bool roundCorners)
    {
        var edges = source.Edges;
        var positions = source.Positions;

        // adjacency: point -> adjacent interior edges
        var pointEdges = new Dictionary<int, List<int>>();
        var clusterParent = new int[source.PointCount];
        for (var pointId = 0; pointId < clusterParent.Length; pointId++)
        {
            clusterParent[pointId] = pointId;
        }

        for (var edgeIndex = 0; edgeIndex < edges.Edges.Length; edgeIndex++)
        {
            var edge = edges.Edges[edgeIndex];
            if (edge.Face1 < 0)
                continue;

            (pointEdges.TryGetValue(edge.PointA, out var listA) ? listA : pointEdges[edge.PointA] = []).Add(edgeIndex);
            (pointEdges.TryGetValue(edge.PointB, out var listB) ? listB : pointEdges[edge.PointB] = []).Add(edgeIndex);
            if (edgeRings[(edgeIndex, edge.PointA)] == edgeRings[(edgeIndex, edge.PointB)])
                Union(clusterParent, edge.PointA, edge.PointB);
        }

        var clusters = new Dictionary<int, List<(int[] Loop, Vector3 Vertex, int PointId)>>();
        var loop = new List<int>();
        foreach (var (pointId, adjacentEdges) in pointEdges)
        {
            if (adjacentEdges.Count < 3 || !TryWalkCornerLoop(source, edgeRings, pointId, adjacentEdges, segments, loop))
                continue;

            OrientOutward(loop, positions[pointId]);
            var root = Find(clusterParent, pointId);
            (clusters.TryGetValue(root, out var members) ? members : clusters[root] = []).Add((loop.ToArray(), positions[pointId], pointId));
        }

        var directedEdges = new HashSet<(int, int)>();
        var nextInLoop = new Dictionary<int, int>();
        foreach (var members in clusters.Values)
        {
            if (members.Count > 1 && TryMergeLoops(members, directedEdges, nextInLoop, loop))
            {
                var vertex = Vector3.Zero;
                foreach (var member in members)
                {
                    vertex += member.Vertex;
                }

                vertex /= members.Count;
                OrientOutward(loop, vertex);
                SetCornerSource(members[0].PointId);
                CloseCorner(loop, vertex, segments, roundness, roundCorners);
                continue;
            }

            foreach (var member in members)
            {
                loop.Clear();
                loop.AddRange(member.Loop);
                SetCornerSource(member.PointId);
                CloseCorner(loop, member.Vertex, segments, roundness, roundCorners);
            }
        }
    }

    /** Corner patches belong to their source point and take the primitive attributes of the first face using it. */
    private void SetCornerSource(int pointId)
    {
        _currentSourcePoint = pointId;
        _currentSourceFace = _pointFirstFaces[pointId];
    }

    private void CollectPointFirstFaces(Geometry mesh)
    {
        if (_pointFirstFaces.Length < mesh.PointCount)
            _pointFirstFaces = new int[mesh.PointCount];

        Array.Fill(_pointFirstFaces, -1, 0, mesh.PointCount);
        for (var faceIndex = mesh.PrimitiveCount - 1; faceIndex >= 0; faceIndex--)
        {
            for (var c = mesh.PrimitiveVertexOffsets[faceIndex]; c < mesh.PrimitiveVertexOffsets[faceIndex + 1]; c++)
                _pointFirstFaces[mesh.VertexPoints[c]] = faceIndex;
        }
    }

    /// <summary>Walks the fan of faces around a vertex and collects the ring points between them.</summary>
    private static bool TryWalkCornerLoop(Geometry source, Dictionary<(int, int), int[]> edgeRings, int pointId, List<int> adjacentEdges,
                                          int segments, List<int> loop)
    {
        var edges = source.Edges;

        // edge -> its arc -> the far face -> that face's other edge at the vertex
        loop.Clear();
        var currentEdgeIndex = adjacentEdges[0];
        var currentFace = edges.Edges[currentEdgeIndex].Face0;
        for (var i = 0; i < adjacentEdges.Count; i++)
        {
            var edge = edges.Edges[currentEdgeIndex];
            var ring = edgeRings[(currentEdgeIndex, pointId)];

            // The arc runs Face0 -> Face1; append it so we leave on the far side of currentFace.
            var forward = edge.Face0 == currentFace;
            for (var s = 0; s < segments; s++)
            {
                var id = forward ? ring[s] : ring[segments - s];
                if (loop.Count == 0 || loop[^1] != id)
                    loop.Add(id);
            }

            var nextFace = forward ? edge.Face1 : edge.Face0;
            if (!TryFindOtherEdgeAtVertex(source, nextFace, pointId, currentEdgeIndex, out currentEdgeIndex))
                return false;

            currentFace = nextFace;
        }

        while (loop.Count > 1 && loop[^1] == loop[0])
        {
            loop.RemoveAt(loop.Count - 1);
        }

        return loop.Count >= 3;
    }

    /// <summary>
    /// Joins the loops of a corner cluster along the rings they share: neighbouring outward loops run
    /// a shared ring in opposite directions, so those edges cancel and the rest is the merged outline.
    /// </summary>
    private static bool TryMergeLoops(List<(int[] Loop, Vector3 Vertex, int PointId)> members, HashSet<(int, int)> directedEdges, Dictionary<int, int> nextInLoop,
                                      List<int> result)
    {
        directedEdges.Clear();
        foreach (var (memberLoop, _, _) in members)
        {
            for (var i = 0; i < memberLoop.Length; i++)
            {
                var from = memberLoop[i];
                var to = memberLoop[(i + 1) % memberLoop.Length];
                if (!directedEdges.Remove((to, from)) && !directedEdges.Add((from, to)))
                    return false;
            }
        }

        nextInLoop.Clear();
        var firstPoint = -1;
        foreach (var (from, to) in directedEdges)
        {
            if (!nextInLoop.TryAdd(from, to))
                return false;

            if (firstPoint < 0)
                firstPoint = from;
        }

        result.Clear();
        if (firstPoint < 0)
            return false;

        var current = firstPoint;
        do
        {
            result.Add(current);
            if (!nextInLoop.TryGetValue(current, out current) || result.Count > nextInLoop.Count)
                return false;
        }
        while (current != firstPoint);

        return result.Count == nextInLoop.Count && result.Count >= 3;
    }

    /** Orients a loop so its polygon normal (Newell) points away from its centroid, toward the vertex it closes. */
    private void OrientOutward(List<int> loop, Vector3 vertex)
    {
        var centroid = Vector3.Zero;
        var loopNormal = Vector3.Zero;
        for (var i = 0; i < loop.Count; i++)
        {
            centroid += _outPositions[loop[i]];
            loopNormal += NewellTerm(_outPositions[loop[i]], _outPositions[loop[(i + 1) % loop.Count]]);
        }

        centroid /= loop.Count;
        if (Vector3.Dot(loopNormal, vertex - centroid) < 0)
            loop.Reverse();
    }

    /** Closes an outward-oriented corner loop with a fan or, for round corners, concentric rings. */
    private void CloseCorner(List<int> loop, Vector3 vertex, int segments, float roundness, bool roundCorners)
    {
        // Fan center: the loop centroid pulled back toward the original vertex, so the
        // patch bulges outward (the centroid itself lies inside the rounded corner).
        var centroid = Vector3.Zero;
        foreach (var id in loop)
        {
            centroid += _outPositions[id];
        }

        centroid /= loop.Count;

        var outwardDir = vertex - centroid;
        var centerNormal = outwardDir.LengthSquared() > 1e-10f ? Vector3.Normalize(outwardDir) : Vector3.UnitY;

        if (!roundCorners || segments == 1)
        {
            var bulge = 1f - 0.25f * roundness;
            var centerId = AddPoint(vertex + (centroid - vertex) * bulge, centerNormal);

            for (var i = 0; i < loop.Count; i++)
            {
                var next = (i + 1) % loop.Count;
                AddTriangle(loop[i], loop[next], centerId);
            }

            return;
        }

        BuildCornerRings(loop, vertex, centerNormal, segments, roundness);
    }

    /// <summary>
    /// Closes a corner with concentric rings carrying the edge profile through the
    /// corner, instead of a single-point fan. The rings are pulled onto a sphere
    /// fitted through the loop points (blended in by roundness), so a fully round
    /// bevel gets the classic rounded-cube corner.
    /// </summary>
    private void BuildCornerRings(List<int> loop, Vector3 vertex, Vector3 outwardNormal, int segments, float roundness)
    {
        // Fit a sphere with its center on the inward axis through the vertex:
        // C = vertex - outwardNormal * d, least-squares over the loop points.
        var sumA = 0f;
        var sumB = 0f;
        var sumAb = 0f;
        var sumBb = 0f;
        foreach (var id in loop)
        {
            var delta = _outPositions[id] - vertex;
            var a = delta.LengthSquared();
            var b = -Vector3.Dot(outwardNormal, delta);
            sumA += a;
            sumB += b;
            sumAb += a * b;
            sumBb += b * b;
        }

        var n = loop.Count;
        var varB = sumBb - sumB * sumB / n;
        var d = varB > 1e-10f ? (sumAb - sumA * sumB / n) / (2f * varB) : 0f;
        var center = vertex - outwardNormal * d;

        var radius = 0f;
        foreach (var id in loop)
        {
            radius += Vector3.Distance(_outPositions[id], center);
        }

        radius /= n;

        // At extreme widths the loop is far from spherical and the fit can overshoot -
        // keep the sphere inside the original vertex so neither pole nor rings spike out.
        if (d > 0)
            radius = MathF.Min(radius, d);

        var pole = center + outwardNormal * radius;
        var poleId = AddPoint(Vector3.Lerp(vertex, pole, roundness), outwardNormal);

        // Rings between the loop (t=0) and the pole (t=1): planar shrink toward the
        // pole, pushed out to the sphere by roundness.
        var previousRing = new int[n];
        var currentRing = new int[n];
        loop.CopyTo(previousRing);
        var polePosition = _outPositions[poleId];

        for (var ringIndex = 1; ringIndex < segments; ringIndex++)
        {
            var t = (float)ringIndex / segments;
            for (var i = 0; i < n; i++)
            {
                var flat = Vector3.Lerp(_outPositions[loop[i]], polePosition, t);
                var fromCenter = flat - center;
                var length = fromCenter.Length();
                var sphereNormal = length > 1e-10f ? fromCenter / length : outwardNormal;
                var position = Vector3.Lerp(flat, center + sphereNormal * radius, roundness);
                var flatNormal = Vector3.Lerp(_outNormals[loop[i]], outwardNormal, t);
                if (flatNormal.LengthSquared() > 1e-10f)
                    flatNormal = Vector3.Normalize(flatNormal);
                var normal = Vector3.Lerp(flatNormal, sphereNormal, roundness);
                if (normal.LengthSquared() > 1e-10f)
                    normal = Vector3.Normalize(normal);
                currentRing[i] = AddPoint(position, normal);
            }

            for (var i = 0; i < n; i++)
            {
                var next = (i + 1) % n;
                _polygon.Add(previousRing[i]);
                _polygon.Add(previousRing[next]);
                _polygon.Add(currentRing[next]);
                _polygon.Add(currentRing[i]);
                AddPolygon(_polygon);
            }

            (previousRing, currentRing) = (currentRing, previousRing);
        }

        for (var i = 0; i < n; i++)
        {
            var next = (i + 1) % n;
            AddTriangle(previousRing[i], previousRing[next], poleId);
        }
    }

    /// <summary>Per corner: how fast it moves when both of its edges move inward at unit speed (in the face plane).</summary>
    private void ComputeCornerVelocities(Geometry mesh)
    {
        var positions = mesh.Positions;
        var offsets = mesh.PrimitiveVertexOffsets;
        var cornerPoints = mesh.VertexPoints;
        if (_cornerVelocities.Length != mesh.VertexCount)
            _cornerVelocities = new Vector3[mesh.VertexCount];

        for (var faceIndex = 0; faceIndex < mesh.PrimitiveCount; faceIndex++)
        {
            var faceNormal = _faceNormals[faceIndex];
            var start = offsets[faceIndex];
            var end = offsets[faceIndex + 1];
            for (var c = start; c < end; c++)
            {
                var previous = positions[cornerPoints[c == start ? end - 1 : c - 1]];
                var next = positions[cornerPoints[c + 1 == end ? start : c + 1]];
                var p = positions[cornerPoints[c]];
                _cornerVelocities[c] = StraightSkeletonInset.MiterVelocity(StraightSkeletonInset.EdgeInwardNormal(previous, p, faceNormal),
                                                                          StraightSkeletonInset.EdgeInwardNormal(p, next, faceNormal));
            }
        }
    }

    private static void ComputeFaceNormals(Geometry mesh, ref Vector3[] faceNormals)
    {
        var positions = mesh.Positions;
        var offsets = mesh.PrimitiveVertexOffsets;
        var cornerPoints = mesh.VertexPoints;
        if (faceNormals.Length != mesh.PrimitiveCount)
            faceNormals = new Vector3[mesh.PrimitiveCount];

        for (var faceIndex = 0; faceIndex < mesh.PrimitiveCount; faceIndex++)
        {
            var normal = Vector3.Zero;
            var start = offsets[faceIndex];
            var end = offsets[faceIndex + 1];
            for (var c = start; c < end; c++)
            {
                var next = c + 1 == end ? start : c + 1;
                normal += NewellTerm(positions[cornerPoints[c]], positions[cornerPoints[next]]);
            }

            faceNormals[faceIndex] = normal.LengthSquared() > 1e-10f ? Vector3.Normalize(normal) : Vector3.UnitY;
        }
    }

    private static Vector3 NewellTerm(Vector3 p0, Vector3 p1)
    {
        return new Vector3((p0.Y - p1.Y) * (p0.Z + p1.Z),
                           (p0.Z - p1.Z) * (p0.X + p1.X),
                           (p0.X - p1.X) * (p0.Y + p1.Y));
    }

    private static float DistanceToSegment(Vector3 p, Vector3 a, Vector3 b)
    {
        var ab = b - a;
        var lengthSq = ab.LengthSquared();
        var t = lengthSq > 1e-20f ? Math.Clamp(Vector3.Dot(p - a, ab) / lengthSq, 0f, 1f) : 0f;
        return Vector3.Distance(p, a + ab * t);
    }

    private static int Find(int[] parent, int index)
    {
        while (parent[index] != index)
        {
            parent[index] = parent[parent[index]];
            index = parent[index];
        }

        return index;
    }

    private static void Union(int[] parent, int a, int b)
    {
        var rootA = Find(parent, a);
        var rootB = Find(parent, b);
        if (rootA != rootB)
            parent[Math.Max(rootA, rootB)] = Math.Min(rootA, rootB);
    }

    private static bool TraversesInOrder(Geometry source, int faceIndex, int pointA, int pointB)
    {
        var start = source.PrimitiveVertexOffsets[faceIndex];
        var end = source.PrimitiveVertexOffsets[faceIndex + 1];
        for (var c = start; c < end; c++)
        {
            var next = c + 1 == end ? start : c + 1;
            if (source.VertexPoints[c] == pointA && source.VertexPoints[next] == pointB)
                return true;
        }

        return false;
    }

    private static int FindCornerInFace(Geometry source, int faceIndex, int pointId)
    {
        var start = source.PrimitiveVertexOffsets[faceIndex];
        var end = source.PrimitiveVertexOffsets[faceIndex + 1];
        for (var c = start; c < end; c++)
        {
            if (source.VertexPoints[c] == pointId)
                return c;
        }

        return start;
    }

    /// <summary>Finds the face's second edge touching the vertex (each vertex has exactly two per face).</summary>
    private static bool TryFindOtherEdgeAtVertex(Geometry source, int faceIndex, int pointId, int excludeEdgeIndex, out int edgeIndex)
    {
        var edges = source.Edges;
        var start = source.PrimitiveVertexOffsets[faceIndex];
        var end = source.PrimitiveVertexOffsets[faceIndex + 1];
        for (var c = start; c < end; c++)
        {
            var next = c + 1 == end ? start : c + 1;
            if (source.VertexPoints[c] != pointId && source.VertexPoints[next] != pointId)
                continue;

            var candidate = edges.CornerEdgeIndices[c];
            if (candidate == excludeEdgeIndex)
                continue;

            var edge = edges.Edges[candidate];
            if (edge.PointA != pointId && edge.PointB != pointId)
                continue;

            edgeIndex = candidate;
            return edge.Face1 >= 0;
        }

        edgeIndex = -1;
        return false;
    }

    private int AddPoint(Vector3 position, Vector3 normal)
    {
        _outPositions.Add(position);
        _outNormals.Add(normal);
        _outPointSources.Add(_currentSourcePoint);
        return _outPositions.Count - 1;
    }

    /** Emits the collected corners as a face, skipping repeats left by collapsed edges, then clears the list. Uses the points' normals unless _polygonNormals has one per corner. */
    private void AddPolygon(List<int> corners)
    {
        var start = _outCorners.Count;
        var hasNormals = _polygonNormals.Count == corners.Count;
        for (var index = 0; index < corners.Count; index++)
        {
            var id = corners[index];
            if (_outCorners.Count > start && _outCorners[^1] == id)
                continue;

            _outCorners.Add(id);
            _outCornerNormals.Add(hasNormals ? _polygonNormals[index] : _outNormals[id]);
        }

        while (_outCorners.Count - start > 1 && _outCorners[^1] == _outCorners[start])
        {
            _outCorners.RemoveAt(_outCorners.Count - 1);
            _outCornerNormals.RemoveAt(_outCornerNormals.Count - 1);
        }

        corners.Clear();
        _polygonNormals.Clear();
        if (_outCorners.Count - start < 3)
        {
            _outCornerNormals.RemoveRange(start, _outCorners.Count - start);
            _outCorners.RemoveRange(start, _outCorners.Count - start);
            return;
        }

        _outFaceOffsets.Add(_outCorners.Count);
        _outFaceSources.Add(_currentSourceFace);
    }

    /// <summary>
    /// Points copy the attributes of their source point; faces those of their source face, mapped through
    /// the flat-face merge back to the input.
    /// </summary>
    private void CarrySourceAttributes(Geometry source, Geometry target, string bevelAttribute)
    {
        _pointStencil.Clear();
        foreach (var point in _outPointSources)
        {
            _pointStencil.Begin();
            if (point >= 0)
                _pointStencil.Push(point, 1);
        }

        _faceStencil.Clear();
        foreach (var meshFace in _outFaceSources)
        {
            _faceStencil.Begin();
            if (meshFace >= 0 && meshFace < _meshFaceSources.Count)
                _faceStencil.Push(_meshFaceSources[meshFace], 1);
        }

        _pointStencil.Apply(source.Attributes, target.Attributes, AttributeDomain.Point, WrittenAttributes);
        _faceStencil.Apply(source.Attributes, target.Attributes, AttributeDomain.Primitive,
                           GeometryAttributeChoices.WritesSelection(bevelAttribute) ? SelectionAttribute : null);
        if (source.Attributes.TryGet<Vector4>(GeometryAttributeNames.Color, AttributeDomain.Vertex, out var vertexColors))
            CarryVertexColors(source, vertexColors.Values, target);
    }

    /// <summary>
    /// Each new vertex takes the color its source point has in the source face, so hard borders between faces stay hard.
    /// Where flat faces were merged and that face doesn't touch the point, another face at the point provides it.
    /// </summary>
    private void CarryVertexColors(Geometry source, Vector4[] sourceColors, Geometry target)
    {
        var firstVertices = new int[source.PointCount];
        Array.Fill(firstVertices, -1);
        for (var vertex = source.VertexCount - 1; vertex >= 0; vertex--)
            firstVertices[source.VertexPoints[vertex]] = vertex;

        var colors = target.Attributes.GetOrCreate<Vector4>(GeometryAttributeNames.Color, AttributeDomain.Vertex, target.VertexCount).Values;
        for (var face = 0; face < target.PrimitiveCount; face++)
        {
            var meshFace = _outFaceSources[face];
            var sourceFace = meshFace >= 0 && meshFace < _meshFaceSources.Count ? _meshFaceSources[meshFace] : -1;
            for (var vertex = target.PrimitiveVertexOffsets[face]; vertex < target.PrimitiveVertexOffsets[face + 1]; vertex++)
            {
                var point = _outPointSources[target.VertexPoints[vertex]];
                var sourceVertex = point >= 0 ? firstVertices[point] : -1;
                if (point >= 0 && sourceFace >= 0)
                {
                    var corner = FindCornerInFace(source, sourceFace, point);
                    if (source.VertexPoints[corner] == point)
                        sourceVertex = corner;
                }

                colors[vertex] = sourceVertex >= 0 ? sourceColors[sourceVertex] : Vector4.One;
            }
        }
    }

    /// <summary>Inset faces keep their marks from earlier ops, except for the Selection, which starts over.</summary>
    private void MarkBevels(Geometry target, string attributeName)
    {
        if (attributeName.Length == 0)
            return;

        var marks = new float[target.PrimitiveCount];
        Array.Fill(marks, 1, _insetFaceCount, marks.Length - _insetFaceCount);
        GeometryFaceMarks.Add(target, attributeName, marks);
    }

    private static readonly string[] SelectionAttribute = [GeometryAttributeNames.Selection];

    private void AddTriangle(int a, int b, int c)
    {
        _polygon.Add(a);
        _polygon.Add(b);
        _polygon.Add(c);
        AddPolygon(_polygon);
    }

    public IStatusProvider.StatusLevel GetStatusLevel()
    {
        return string.IsNullOrEmpty(_statusMessage) ? IStatusProvider.StatusLevel.Success : IStatusProvider.StatusLevel.Warning;
    }

    public string GetStatusMessage() => _statusMessage;

    #region ICustomDropdownHolder - the float attributes of the last input as selections
    string ICustomDropdownHolder.GetValueForInput(Guid inputId) => GeometryAttributeChoices.GetSelectionDisplayValue(Selection.GetCurrentValue(), _lastSource);

    IEnumerable<string> ICustomDropdownHolder.GetOptionsForInput(Guid inputId) => GeometryAttributeChoices.GetSelectionOptions(_lastSource);

    void ICustomDropdownHolder.HandleResultForInput(Guid inputId, string selected, bool isAListItem)
    {
        if (inputId == Selection.Input.InputDefinition.Id && selected != null)
            Selection.SetTypedInputValue(GeometryAttributeChoices.ToSelectionValue(selected));
    }
    #endregion

    public bool TryGetProgress(out float progress) => _asyncComputation.TryGetUiProgress(out progress);

    /** Fraction of an edge, or of the distance to another edge of the face, a corner may move across. */
    private const float MaxShareOfDistance = 0.45f;

    /** Skeleton corners closer than this fraction of the width after the inset are welded. */
    private const float CollapseWeldFactor = 1e-3f;

    private readonly Geometry _output = new();
    private readonly AsyncComputation<Geometry> _asyncComputation = new();
    private readonly ResultChangePulse _resultChange = new();
    private readonly List<Vector3> _outPositions = [];
    private readonly List<Vector3> _outNormals = [];

    /** Per output point: the input point it bevels, -1 if none. */
    private readonly List<int> _outPointSources = [];

    /** Per output face: the face of the merged mesh it belongs to, -1 if none. */
    private readonly List<int> _outFaceSources = [];

    /** Per face of the merged mesh: the input face it starts with. */
    private readonly List<int> _meshFaceSources = [];

    private int[] _pointFirstFaces = [];
    private int _currentSourcePoint = -1;
    private int _currentSourceFace = -1;

    /** The inset faces come first, followed by the faces of the bevel. */
    private int _insetFaceCount;
    private readonly GeometryAttributeStencil _pointStencil = new();
    private readonly GeometryAttributeStencil _faceStencil = new();
    private static readonly string[] WrittenAttributes = [GeometryAttributeNames.Normal];
    private readonly List<int> _outFaceOffsets = [];
    private readonly List<int> _outCorners = [];
    private readonly List<int> _polygon = [];
    private readonly List<Vector3> _polygonNormals = [];
    private readonly List<Vector3> _outCornerNormals = [];
    private readonly HashSet<(int LowPoint, int HighPoint)> _beveledPairs = [];

    /** Input points on borders whose corners BevelCorners may replace. */
    private readonly HashSet<int> _outlinePoints = [];

    private readonly List<Fan> _fans = [];
    private readonly List<int> _fanCorners = [];
    private readonly List<int> _fanEdges = [];
    private bool[] _isEdgeBeveled = [];
    private bool[] _isCornerInFan = [];
    private int[] _cornerFaces = [];

    /** Per input point: the output point that keeps its position, -1 if none. */
    private int[] _keptPoints = [];

    /** Per corner: points of the neighbouring faces to add to the outline before and after its own point, -1 if none. */
    private int[] _pointsBefore = [];

    private int[] _pointsAfter = [];

    /** Corners that are replaced by the profile of a bevel ending there. */
    private readonly Dictionary<int, int[]> _cornerProfiles = [];

    private readonly Dictionary<(int PointId, int EdgeIndex), int> _cutPoints = [];
    private readonly GeometrySelection _selection = new();
    private string _statusMessage = string.Empty;
    private Geometry _lastSource;

    /** Below this sine between a beveled and an untouched edge, the bevel tapers to a point instead of sliding far along the edge. */
    private const float MinSlideSine = 0.2f;

    /** Corners sliding along the same edge are welded if they are closer than this fraction of the width. */
    private const float SlideWeldFactor = 1e-3f;

    private readonly StraightSkeletonInset _skeleton = new();
    private readonly List<int> _cornerSlots = [];
    private readonly Dictionary<(int PointId, int LowInsetId, int HighInsetId), int[]> _ringsByEnds = [];
    private int[] _slotPointIds = new int[64];
    private int[] _insetPointIds = [];
    private Vector3[] _faceNormals = [];
    private Vector3[] _cornerVelocities = [];
    private float[] _pointWidths = [];

    [Input(Guid = "46a2c9e2-7b5d-45ce-9955-b1c0b1bb01db")]
    public readonly InputSlot<Geometry> Geometry = new();

    [Input(Guid = "ce40061f-b853-41be-bbef-0db172bbad7f")]
    public readonly InputSlot<float> Width = new();

    [Input(Guid = "5c23fb6d-c4c7-4256-a2d4-3ddd76aed6e4", MappedType = typeof(Methods))]
    public readonly InputSlot<int> Method = new();

    [Input(Guid = "88b2db34-b099-4fa6-8875-743dc40fd367")]
    public readonly InputSlot<float> FlatAngle = new();

    [Input(Guid = "e9085eac-dc15-4ecf-862d-869e66981418")]
    public readonly InputSlot<int> Segments = new();

    [Input(Guid = "091c932c-a7bb-487e-97c5-093e9838a700")]
    public readonly InputSlot<float> Roundness = new();

    [Input(Guid = "c86a32c2-feeb-4c05-b2c0-cf54076247bb")]
    public readonly InputSlot<bool> FlatShading = new();

    [Input(Guid = "3f8b1c4d-92e6-4a17-b5d0-6a4c8e2f7d19")]
    public readonly InputSlot<bool> RoundCorners = new();

    [Input(Guid = "a4d17e36-5b82-4f0c-9c61-3e8f2d7b5a90")]
    public readonly InputSlot<bool> BevelCorners = new();

    [Input(Guid = "8d5c2a97-40e1-4b68-93fd-6b0e8c4a2d75")]
    public readonly InputSlot<bool> Async = new();

    [Input(Guid = "e27b5d90-6f3a-4c18-a5d4-91b8c06e2f73")]
    public readonly InputSlot<string> Selection = new();

    [Input(Guid = "592826b4-24db-43dc-b829-08b77a4f81f2")]
    public readonly InputSlot<string> SetBevel = new();

    /** The op works on the polygons; the curves are appended to its result unchanged. */
    private readonly GeometryPolygonFilter _polygons = new();
    private readonly GeometryCurvePassThrough _curves = new();
}
