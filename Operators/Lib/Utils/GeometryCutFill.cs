#nullable enable
using System;
using System.Collections.Generic;
using System.Numerics;
using T3.Core.DataTypes;

namespace Lib.Utils;

/// <summary>
/// Closes the openings that <see cref="GeometryPlaneCut"/> leaves with flat polygons, and marks them and the rim of the
/// cut. The polygons use the points of the rim, so a closed surface stays closed. Holes are joined to their outline
/// through zero-width slits, whose edges get the IsBridge attribute. Openings that were there before the cut stay open.
/// Reuse one per op; it keeps its buffers.
/// </summary>
internal sealed class GeometryCutFill
{
    /// <param name="Center">Origin of the texture coordinates of the new polygons, on the plane.</param>
    /// <param name="Normal">Points to the side that was kept.</param>
    /// <param name="Right">Direction of U on the plane, perpendicular to Normal.</param>
    /// <param name="Tolerance">The one used for the cut.</param>
    /// <param name="CutAttribute">Primitive attribute that is 1 on the new polygons. Empty writes nothing.</param>
    /// <param name="RimAttribute">Edge attribute that is 1 where the plane cuts the surface. Empty writes nothing.</param>
    public readonly record struct Settings(Vector3 Center, Vector3 Normal, Vector3 Right, float Tolerance, bool Fills,
                                           string CutAttribute, string RimAttribute);

    public GeometryCutFill()
    {
        _compareNodes = (a, b) => _nodes[a].Position.X.CompareTo(_nodes[b].Position.X);
        _compareCaps = (a, b) =>
                       {
                           var order = GetPartEnd(a.Part).CompareTo(GetPartEnd(b.Part));
                           return order != 0 ? order : a.Start.CompareTo(b.Start);
                       };
    }

    /// <summary>Whether the last call left parts of the rim open, because the surface has gaps there.</summary>
    public bool HasOpenRim { get; private set; }

    /// <param name="cutter">Right after it made <paramref name="cut"/> from <paramref name="source"/>.</param>
    /// <returns>The cut geometry if nothing was added, otherwise this object's own geometry, which the next call overwrites.</returns>
    public Geometry Apply(GeometryPlaneCut cutter, Geometry source, Geometry cut, in Settings settings)
    {
        _cut = cut;
        _settings = settings;
        HasOpenRim = false;
        _rim.Clear();
        _capCorners.Clear();
        _caps.Clear();
        _bridges.Clear();
        if (!ReferenceEquals(cut, source))
        {
            _up = Vector3.Cross(settings.Right, settings.Normal);
            CollectRim(cutter, source);
            if (settings.Fills && _rim.Count > 0)
                Fill();
        }

        // Without a selected face, the Selection would silently disable the ops that follow
        var cutAttribute = _caps.Count == 0 && GeometryAttributeChoices.WritesSelection(settings.CutAttribute) ? string.Empty : settings.CutAttribute;
        var rimAttribute = _rim.Count == 0 && GeometryAttributeChoices.WritesSelection(settings.RimAttribute) ? string.Empty : settings.RimAttribute;
        var needsMarks = cutAttribute.Length > 0 && !cut.Attributes.TryGet<float>(cutAttribute, AttributeDomain.Primitive, out _)
                         || rimAttribute.Length > 0 && (_rim.Count > 0 || !cut.Attributes.TryGet<float>(rimAttribute, AttributeDomain.Edge, out _));
        if (_caps.Count == 0 && !needsMarks)
            return cut;

        WriteTopology();
        WriteAttributes(cutAttribute, rimAttribute);
        return _output;
    }

    #region rim
    /** Finds the edges on the plane that lost their neighbor in the cut. */
    private void CollectRim(GeometryPlaneCut cutter, Geometry source)
    {
        // Edges that were on the plane before are open because of the cut only if they weren't open already. Meshes with
        // split points are open everywhere, so points at the same position count as one here.
        _welder.Clear(_settings.Tolerance * WeldToleranceFactor);
        _sourceUses.Clear();
        foreach (var polygon in source.Polygons)
        {
            if (polygon.VertexCount == 0)
                continue;

            var previous = polygon.GetPointIndex(polygon.VertexCount - 1);
            var wasOnPlane = cutter.IsSourcePointOnPlane(previous);
            for (var corner = 0; corner < polygon.VertexCount; corner++)
            {
                var point = polygon.GetPointIndex(corner);
                var isOnPlane = cutter.IsSourcePointOnPlane(point);
                if (isOnPlane && wasOnPlane)
                    AddUse(_sourceUses, _welder.GetId(source.Positions[previous]), _welder.GetId(source.Positions[point]));

                previous = point;
                wasOnPlane = isOnPlane;
            }
        }

        BuildPrimitiveParts();
        _onPlane.Clear();
        _cutUses.Clear();
        foreach (var polygon in _cut.Polygons)
        {
            var part = _primitiveParts[polygon.PrimitiveIndex];
            for (var corner = 0; corner < polygon.VertexCount; corner++)
            {
                var next = (corner + 1) % polygon.VertexCount;
                var a = polygon.GetPointIndex(corner);
                var b = polygon.GetPointIndex(next);
                if (a == b || !IsOnPlane(cutter, a) || !IsOnPlane(cutter, b))
                    continue;

                _onPlane.Add(new RimEdge(a, b, polygon.VertexStart + corner, polygon.VertexStart + next, polygon.PrimitiveIndex, part));
                if (_sourceUses.Count > 0 && WasEdge(cutter, a, b, out var weldedA, out var weldedB, out _))
                    AddUse(_cutUses, weldedA, weldedB);
            }
        }

        Cancel(_onPlane, isPerPart: true);
        foreach (var edge in _onPlane)
        {
            if (_sourceUses.Count > 0 && WasEdge(cutter, edge.A, edge.B, out var weldedA, out var weldedB, out var usesBefore))
            {
                var uses = _cutUses.GetValueOrDefault(GetKey(weldedA, weldedB));
                if (uses == 0 || uses == usesBefore)
                    continue;
            }

            _rim.Add(edge);
        }
    }

    private bool IsOnPlane(GeometryPlaneCut cutter, int point)
    {
        var sourcePoint = cutter.GetSourcePoint(point);
        return sourcePoint < 0 || cutter.IsSourcePointOnPlane(sourcePoint);
    }

    /** Whether the source had this edge, and by how much more often in one direction than in the other. */
    private bool WasEdge(GeometryPlaneCut cutter, int a, int b, out int weldedA, out int weldedB, out int uses)
    {
        weldedA = weldedB = uses = 0;
        if (cutter.GetSourcePoint(a) < 0 || cutter.GetSourcePoint(b) < 0)
            return false;

        weldedA = _welder.GetId(_cut.Positions[a]);
        weldedB = _welder.GetId(_cut.Positions[b]);
        return _sourceUses.TryGetValue(GetKey(weldedA, weldedB), out uses);
    }

    private static void AddUse(Dictionary<(int, int), int> uses, int a, int b)
    {
        if (a == b)
            return;

        var key = GetKey(a, b);
        uses[key] = uses.GetValueOrDefault(key) + (a < b ? 1 : -1);
    }

    /** Removes pairs of edges that run in opposite directions: there the surface continues. */
    private void Cancel(List<RimEdge> edges, bool isPerPart)
    {
        _opposites.Clear();
        _isUsed.Clear();
        for (var index = 0; index < edges.Count; index++)
        {
            var edge = edges[index];
            var part = isPerPart ? edge.Part : NoPart;
            _isUsed.Add(false);
            if (_opposites.TryGetValue((edge.B, edge.A, part), out var opposite))
            {
                _isUsed[index] = true;
                _isUsed[opposite] = true;
                var next = _nextWithSameStart[opposite];
                if (next < 0)
                {
                    _opposites.Remove((edge.B, edge.A, part));
                }
                else
                {
                    _opposites[(edge.B, edge.A, part)] = next;
                }

                SetNext(index, -1);
                continue;
            }

            SetNext(index, _opposites.GetValueOrDefault((edge.A, edge.B, part), -1));
            _opposites[(edge.A, edge.B, part)] = index;
        }

        RemoveUsed(edges);
    }

    private void RemoveUsed(List<RimEdge> edges)
    {
        var count = 0;
        for (var index = 0; index < edges.Count; index++)
        {
            if (!_isUsed[index])
                edges[count++] = edges[index];
        }

        edges.RemoveRange(count, edges.Count - count);
    }

    private void SetNext(int index, int next)
    {
        if (index == _nextWithSameStart.Count)
        {
            _nextWithSameStart.Add(next);
        }
        else
        {
            _nextWithSameStart[index] = next;
        }
    }

    private void BuildPrimitiveParts()
    {
        if (_primitiveParts.Length < _cut.PrimitiveCount)
            _primitiveParts = new int[_cut.PrimitiveCount];

        Array.Fill(_primitiveParts, NoPart, 0, _cut.PrimitiveCount);
        for (var part = 0; part < _cut.Parts.Length; part++)
            Array.Fill(_primitiveParts, part, _cut.Parts[part].PrimitiveStart, _cut.Parts[part].PrimitiveCount);
    }
    #endregion

    #region loops
    /**
     * Parts are closed on their own as far as possible. What stays open is tried again with points at the same position
     * joined, for meshes with split points, and finally across parts, for surfaces that are spread over several.
     */
    private void Fill()
    {
        _open.Clear();
        _open.AddRange(_rim);
        FillLoops(isPerPart: true);
        if (_open.Count == 0)
            return;

        _welder.Clear(_settings.Tolerance * WeldToleranceFactor);
        for (var index = 0; index < _open.Count; index++)
        {
            var edge = _open[index];
            _open[index] = edge with { A = _welder.GetId(_cut.Positions[edge.A]), B = _welder.GetId(_cut.Positions[edge.B]) };
        }

        _isUsed.Clear();
        foreach (var edge in _open)
            _isUsed.Add(edge.A == edge.B);

        RemoveUsed(_open);
        FillLoops(isPerPart: true);
        FillLoops(isPerPart: false);
        HasOpenRim = _open.Count > 0;
    }

    /** Fills what is closed among the open edges and removes it from them. */
    private void FillLoops(bool isPerPart)
    {
        Cancel(_open, isPerPart);
        _starts.Clear();
        _isUsed.Clear();
        _isInLoop.Clear();
        for (var index = 0; index < _open.Count; index++)
        {
            var key = (_open[index].A, isPerPart ? _open[index].Part : NoPart);
            SetNext(index, _starts.GetValueOrDefault(key, -1));
            _starts[key] = index;
            _isUsed.Add(false);
            _isInLoop.Add(false);
        }

        _loopEdges.Clear();
        _loops.Clear();
        for (var index = 0; index < _open.Count; index++)
        {
            if (!_isUsed[index])
                TraceLoop(index, isPerPart);
        }

        // Loops of one part are next to each other because its primitives are
        for (var first = 0; first < _loops.Count;)
        {
            var end = first + 1;
            while (end < _loops.Count && (!isPerPart || _loops[end].Part == _loops[first].Part))
                end++;

            FillGroup(first, end);
            first = end;
        }

        (_isUsed, _isInLoop) = (_isInLoop, _isUsed);
        RemoveUsed(_open);
    }

    /** Follows the rim in the direction of its faces until it is back at the first edge. */
    private void TraceLoop(int firstEdge, bool isPerPart)
    {
        var loopStart = _loopEdges.Count;
        var current = firstEdge;
        while (true)
        {
            _isUsed[current] = true;
            _loopEdges.Add(current);
            var next = FindNext(current, firstEdge, isPerPart);
            if (next == firstEdge)
                break;

            if (next < 0)
            {
                _loopEdges.RemoveRange(loopStart, _loopEdges.Count - loopStart);
                return;
            }

            current = next;
        }

        for (var index = loopStart; index < _loopEdges.Count; index++)
            _isInLoop[_loopEdges[index]] = true;

        AddLoop(loopStart, _loopEdges.Count - loopStart);
    }

    /** Where several outlines touch in a point, the sharpest turn keeps them apart. */
    private int FindNext(int current, int firstEdge, bool isPerPart)
    {
        var edge = _open[current];
        var candidate = _starts.GetValueOrDefault((edge.B, isPerPart ? edge.Part : NoPart), -1);
        var best = -1;
        var bestTurn = double.MaxValue;
        while (candidate >= 0)
        {
            if (!_isUsed[candidate] || candidate == firstEdge)
            {
                var turn = _nextWithSameStart[candidate] < 0 && best < 0 ? 0 : GetTurn(edge, _open[candidate]);
                if (turn < bestTurn)
                {
                    best = candidate;
                    bestTurn = turn;
                }
            }

            candidate = _nextWithSameStart[candidate];
        }

        return best;
    }

    /** Negative to the right, where the material is while following the faces. */
    private double GetTurn(in RimEdge from, in RimEdge to)
    {
        var a = Project(from.VertexB) - Project(from.VertexA);
        var b = Project(to.VertexB) - Project(to.VertexA);
        var turn = Math.Atan2(a.X * b.Y - a.Y * b.X, a.X * b.X + a.Y * b.Y);

        // Turning back is the widest turn in either direction
        return turn < -Math.PI + 1e-6 ? Math.PI : turn;
    }

    private void AddLoop(int start, int count)
    {
        var min = new Point2(double.MaxValue, double.MaxValue);
        var max = new Point2(double.MinValue, double.MinValue);
        var area = 0.0;
        var longestSquared = -1.0;
        var middle = default(Point2);
        var previous = Project(_open[_loopEdges[start + count - 1]].VertexA);
        for (var index = start; index < start + count; index++)
        {
            var point = Project(_open[_loopEdges[index]].VertexA);
            area -= previous.X * point.Y - previous.Y * point.X;
            min = new Point2(Math.Min(min.X, point.X), Math.Min(min.Y, point.Y));
            max = new Point2(Math.Max(max.X, point.X), Math.Max(max.Y, point.Y));
            var step = point - previous;
            var lengthSquared = step.X * step.X + step.Y * step.Y;
            if (lengthSquared > longestSquared)
            {
                longestSquared = lengthSquared;
                middle = new Point2((point.X + previous.X) * 0.5, (point.Y + previous.Y) * 0.5);
            }

            previous = point;
        }

        _loops.Add(new Loop(start, count, _open[_loopEdges[start]].Part, area, min, max, middle));
    }
    #endregion

    #region caps
    /**
     * An outline that isn't inside of another one decides which direction surrounds material; loops inside of it that run
     * the other way are holes.
     */
    private void FillGroup(int first, int end)
    {
        _holes.Clear();
        for (var index = first; index < end; index++)
        {
            var loop = _loops[index];
            var root = index;
            for (var other = first; other < end; other++)
            {
                if (Math.Abs(_loops[other].Area) > Math.Abs(_loops[root].Area) && Contains(_loops[other], loop))
                    root = other;
            }

            if (_loops[root].Area > 0 == loop.Area > 0)
                continue;

            var parent = root;
            for (var other = first; other < end; other++)
            {
                if (_loops[other].Area > 0 == _loops[root].Area > 0
                    && Math.Abs(_loops[other].Area) > Math.Abs(loop.Area)
                    && Math.Abs(_loops[other].Area) < Math.Abs(_loops[parent].Area)
                    && Contains(_loops[other], loop))
                    parent = other;
            }

            _holes.Add((parent, index));
        }

        for (var index = first; index < end; index++)
        {
            if (!IsHole(index))
                AddCap(index);
        }
    }

    private bool IsHole(int loop)
    {
        foreach (var hole in _holes)
        {
            if (hole.Loop == loop)
                return true;
        }

        return false;
    }

    private bool Contains(in Loop outer, in Loop inner)
    {
        var point = inner.Middle;
        if (point.X < outer.Min.X || point.X > outer.Max.X || point.Y < outer.Min.Y || point.Y > outer.Max.Y)
            return false;

        var isInside = false;
        var previous = Project(_open[_loopEdges[outer.Start + outer.Count - 1]].VertexA);
        for (var index = outer.Start; index < outer.Start + outer.Count; index++)
        {
            var current = Project(_open[_loopEdges[index]].VertexA);
            if (current.Y > point.Y != previous.Y > point.Y
                && point.X < (previous.X - current.X) * (point.Y - current.Y) / (previous.Y - current.Y) + current.X)
                isInside = !isInside;

            previous = current;
        }

        return isInside;
    }

    private void AddCap(int outline)
    {
        // The search for bridges expects the outline to run counter-clockwise, which it doesn't on inside-out surfaces
        _isFlipped = _loops[outline].Area < 0;
        _nodes.Clear();
        var firstNode = AddNodes(_loops[outline]);

        _holeNodes.Clear();
        foreach (var hole in _holes)
        {
            if (hole.Parent != outline)
                continue;

            var node = AddNodes(_loops[hole.Loop]);
            var leftmost = node;
            for (var other = _nodes[node].Next; other != node; other = _nodes[other].Next)
            {
                if (IsLeftOf(_nodes[other].Position, _nodes[leftmost].Position))
                    leftmost = other;
            }

            _holeNodes.Add(leftmost);
        }

        // From left to right, so a bridge can end at the holes already joined
        _holeNodes.Sort(_compareNodes);
        foreach (var hole in _holeNodes)
        {
            var target = FindBridge(hole, firstNode);
            if (target < 0)
            {
                // Only possible where outlines cross each other. The surface still gets closed.
                AddCapFrom(hole, _loops[outline]);
                continue;
            }

            Join(target, hole);
        }

        AddCapFrom(firstNode, _loops[outline]);
    }

    /** Takes the attributes of the face with the longest edge at the opening. */
    private void AddCapFrom(int firstNode, in Loop outline)
    {
        var start = _capCorners.Count;
        var node = firstNode;
        do
        {
            _capCorners.Add(_nodes[node].Vertex);
            node = _nodes[node].Next;
        }
        while (node != firstNode);

        // Nodes run in the direction that surrounds the material counter-clockwise
        if (_isFlipped)
            _capCorners.Reverse(start, _capCorners.Count - start);

        var neighbor = 0;
        var longestSquared = -1f;
        for (var index = outline.Start; index < outline.Start + outline.Count; index++)
        {
            var edge = _open[_loopEdges[index]];
            var lengthSquared = Vector3.DistanceSquared(GetVertexPosition(edge.VertexA), GetVertexPosition(edge.VertexB));
            if (lengthSquared <= longestSquared)
                continue;

            longestSquared = lengthSquared;
            neighbor = edge.Primitive;
        }

        _caps.Add(new Cap(start, _capCorners.Count - start, outline.Part, neighbor, _isFlipped));
    }

    private int AddNodes(in Loop loop)
    {
        var first = _nodes.Count;
        for (var index = 0; index < loop.Count; index++)
        {
            // Loops follow the faces of the rim, the new polygon runs the other way
            var step = _isFlipped ? index : loop.Count - 1 - index;
            var vertex = _open[_loopEdges[loop.Start + step]].VertexA;
            _nodes.Add(new Node(vertex, Project(vertex), first + (index + loop.Count - 1) % loop.Count, first + (index + 1) % loop.Count));
        }

        return first;
    }

    private static bool IsLeftOf(Point2 a, Point2 b) => a.X < b.X || a.X == b.X && a.Y < b.Y;

    /**
     * Finds a node of the outline that is visible from the leftmost node of a hole: the ray to the left hits an edge, and
     * of its left end and all nodes in the triangle between them, the one with the flattest angle can't be hidden.
     */
    private int FindBridge(int hole, int outline)
    {
        var from = _nodes[hole].Position;
        var hitX = double.NegativeInfinity;
        var best = -1;
        var node = outline;
        do
        {
            var a = _nodes[node].Position;
            var b = _nodes[_nodes[node].Next].Position;
            if (from.Y <= a.Y && from.Y >= b.Y && a.Y != b.Y)
            {
                var x = a.X + (from.Y - a.Y) * (b.X - a.X) / (b.Y - a.Y);
                if (x <= from.X && x > hitX)
                {
                    hitX = x;
                    best = a.X < b.X ? node : _nodes[node].Next;
                }
            }

            node = _nodes[node].Next;
        }
        while (node != outline);

        if (best < 0)
            return -1;

        var corner = _nodes[best].Position;
        var flattest = double.PositiveInfinity;
        var start = best;
        node = start;
        do
        {
            var point = _nodes[node].Position;
            if (from.X >= point.X && point.X >= corner.X && from.X != point.X
                && IsInTriangle(new Point2(from.Y < corner.Y ? from.X : hitX, from.Y), corner,
                                new Point2(from.Y < corner.Y ? hitX : from.X, from.Y), point))
            {
                var slope = Math.Abs(from.Y - point.Y) / (from.X - point.X);
                var isBetter = slope < flattest
                               || slope == flattest && (point.X > _nodes[best].Position.X
                                                        || point.X == _nodes[best].Position.X && IsSectorInside(best, node));
                if (isBetter && IsLocallyInside(node, hole))
                {
                    best = node;
                    flattest = slope;
                }
            }

            node = _nodes[node].Next;
        }
        while (node != start);

        return best;
    }

    /** Joins the hole to the outline with a slit: both ends get a second node. */
    private void Join(int target, int hole)
    {
        var targetNode = _nodes[target];
        var holeNode = _nodes[hole];
        var targetCopy = _nodes.Count;
        var holeCopy = targetCopy + 1;
        _nodes.Add(targetNode with { Previous = holeCopy });
        _nodes.Add(holeNode with { Next = targetCopy });
        _nodes[targetNode.Next] = _nodes[targetNode.Next] with { Previous = targetCopy };
        _nodes[holeNode.Previous] = _nodes[holeNode.Previous] with { Next = holeCopy };
        _nodes[target] = _nodes[target] with { Next = hole };
        _nodes[hole] = _nodes[hole] with { Previous = target };
        _bridges.Add(GetKey(_cut.VertexPoints[targetNode.Vertex], _cut.VertexPoints[holeNode.Vertex]));
    }

    /** Negative for a turn to the left. */
    private static double GetArea(Point2 a, Point2 b, Point2 c) => (b.Y - a.Y) * (c.X - b.X) - (b.X - a.X) * (c.Y - b.Y);

    private static bool IsInTriangle(Point2 a, Point2 b, Point2 c, Point2 point)
    {
        var ab = GetArea(a, b, point);
        var bc = GetArea(b, c, point);
        var ca = GetArea(c, a, point);
        return ab >= 0 && bc >= 0 && ca >= 0 || ab <= 0 && bc <= 0 && ca <= 0;
    }

    /** Whether a line to another node starts into the polygon. */
    private bool IsLocallyInside(int node, int other)
    {
        var position = _nodes[node].Position;
        var previous = _nodes[_nodes[node].Previous].Position;
        var next = _nodes[_nodes[node].Next].Position;
        var target = _nodes[other].Position;
        return GetArea(previous, position, next) < 0
                   ? GetArea(position, target, next) >= 0 && GetArea(position, previous, target) >= 0
                   : GetArea(position, target, previous) < 0 || GetArea(position, next, target) < 0;
    }

    /** For nodes at the same position: whether the corner of the second one is within that of the first. */
    private bool IsSectorInside(int outer, int inner)
    {
        var position = _nodes[outer].Position;
        return GetArea(_nodes[_nodes[outer].Previous].Position, position, _nodes[_nodes[inner].Previous].Position) < 0
               && GetArea(_nodes[_nodes[inner].Next].Position, position, _nodes[_nodes[outer].Next].Position) < 0;
    }
    #endregion

    #region output
    /** Copies the cut geometry. The new polygons follow the last primitive of their part. */
    private void WriteTopology()
    {
        _output.Resize(_cut.PointCount, _cut.PrimitiveCount + _caps.Count, _cut.VertexCount + _capCorners.Count);
        _cut.Positions.CopyTo(_output.Positions, 0);
        _vertexStencil.Clear();
        _primitiveStencil.Clear();
        _capPrimitives.Clear();
        _primitiveCount = 0;
        _vertexCount = 0;

        if (_output.Parts.Length != _cut.Parts.Length)
            _output.Parts = new PrimitivePart[_cut.Parts.Length];

        BuildPrimitiveParts();
        if (_newPrimitiveIndices.Length < _cut.PrimitiveCount + 1)
            _newPrimitiveIndices = new int[_cut.PrimitiveCount + 1];

        _caps.Sort(_compareCaps);
        var nextCap = 0;
        for (var primitive = 0; primitive < _cut.PrimitiveCount; primitive++)
        {
            _newPrimitiveIndices[primitive] = _primitiveCount;
            BeginPrimitive(primitive, _cut.PrimitiveKind[primitive], _cut.PrimitiveClosed[primitive]);
            for (var vertex = _cut.PrimitiveVertexOffsets[primitive]; vertex < _cut.PrimitiveVertexOffsets[primitive + 1]; vertex++)
                AddVertex(vertex);

            var part = _primitiveParts[primitive];
            if (part == NoPart || GetPartEnd(part) != primitive + 1)
                continue;

            while (nextCap < _caps.Count && _caps[nextCap].Part == part)
                AddCapPrimitive(_caps[nextCap++]);
        }

        while (nextCap < _caps.Count)
            AddCapPrimitive(_caps[nextCap++]);

        _newPrimitiveIndices[_cut.PrimitiveCount] = _primitiveCount;
        _output.PrimitiveVertexOffsets[_primitiveCount] = _vertexCount;
        for (var index = 0; index < _cut.Parts.Length; index++)
            _output.Parts[index] = _cut.Parts[index] with { PrimitiveStart = _newPrimitiveIndices[_cut.Parts[index].PrimitiveStart] };

        foreach (var cap in _caps)
        {
            if (cap.Part != NoPart)
                _output.Parts[cap.Part] = _output.Parts[cap.Part] with { PrimitiveCount = _output.Parts[cap.Part].PrimitiveCount + 1 };
        }

        _output.InvalidateTopologyCaches();
    }

    private int GetPartEnd(int part) => part == NoPart ? int.MaxValue : _cut.Parts[part].PrimitiveStart + _cut.Parts[part].PrimitiveCount;

    private void AddCapPrimitive(in Cap cap)
    {
        _capPrimitives.Add((_primitiveCount, cap.IsFlipped));
        BeginPrimitive(cap.Neighbor, PrimitiveKinds.Polygon, isClosed: true);
        for (var corner = cap.Start; corner < cap.Start + cap.Count; corner++)
            AddVertex(_capCorners[corner]);
    }

    private void BeginPrimitive(int source, PrimitiveKinds kind, bool isClosed)
    {
        _output.PrimitiveKind[_primitiveCount] = kind;
        _output.PrimitiveClosed[_primitiveCount] = isClosed;
        _output.PrimitiveVertexOffsets[_primitiveCount] = _vertexCount;
        _primitiveStencil.AddCopy(source);
        _primitiveCount++;
    }

    private void AddVertex(int source)
    {
        _output.VertexPoints[_vertexCount] = _cut.VertexPoints[source];
        _vertexStencil.AddCopy(source);
        _vertexCount++;
    }

    private void WriteAttributes(string cutAttribute, string rimAttribute)
    {
        var source = _cut.Attributes;
        var target = _output.Attributes;
        GeometryAttributeCleanup.RemoveStale(target, source, cutAttribute);
        CopyShared(AttributeDomain.Point, _cut.PointCount);
        CopyShared(AttributeDomain.Part, _cut.Parts.Length);
        _vertexStencil.Apply(source, target, AttributeDomain.Vertex);
        _primitiveStencil.Apply(source, target, AttributeDomain.Primitive);
        _edges.Carry(_cut, _output);

        WriteCapNormals();
        WriteCapTexCoords(GeometryAttributeNames.TexCoord);
        WriteCapTexCoords(GeometryAttributeNames.TexCoord2);
        if (_bridges.Count > 0)
            MarkEdges(GeometryAttributeNames.IsBridge, _bridges);

        if (cutAttribute.Length > 0)
            WriteCutMarks(cutAttribute);

        if (rimAttribute.Length > 0)
            WriteRimMarks(rimAttribute);
    }

    private void CopyShared(AttributeDomain domain, int count)
    {
        _copyStencil.Clear();
        for (var index = 0; index < count; index++)
            _copyStencil.AddCopy(index);

        _copyStencil.Apply(_cut.Attributes, _output.Attributes, domain);
    }

    private void WriteCapNormals()
    {
        var attributes = _output.Attributes;
        attributes.TryGet<Vector3>(GeometryAttributeNames.Normal, AttributeDomain.Vertex, out var vertexNormals);
        attributes.TryGet<Vector3>(GeometryAttributeNames.Normal, AttributeDomain.Primitive, out var primitiveNormals);
        foreach (var (primitive, isFlipped) in _capPrimitives)
        {
            var normal = isFlipped ? _settings.Normal : -_settings.Normal;
            if (primitiveNormals != null)
                primitiveNormals.Values[primitive] = normal;

            if (vertexNormals != null)
                Array.Fill(vertexNormals.Values, normal, _output.PrimitiveVertexOffsets[primitive], _output.GetPrimitiveVertexCount(primitive));
        }
    }

    /** One unit of the geometry is one unit of the texture. */
    private void WriteCapTexCoords(string name)
    {
        if (!_output.Attributes.TryGet<Vector2>(name, AttributeDomain.Vertex, out var texCoords))
            return;

        foreach (var (primitive, _) in _capPrimitives)
        {
            for (var vertex = _output.PrimitiveVertexOffsets[primitive]; vertex < _output.PrimitiveVertexOffsets[primitive + 1]; vertex++)
            {
                var offset = _output.Positions[_output.VertexPoints[vertex]] - _settings.Center;
                texCoords.Values[vertex] = new Vector2(Vector3.Dot(offset, _settings.Right), Vector3.Dot(offset, _up));
            }
        }
    }

    private void WriteCutMarks(string name)
    {
        // Marks of an earlier cut stay, but not those this op wrote in the last update
        if (!_cut.Attributes.TryGet<float>(name, AttributeDomain.Primitive, out _)
            && _output.Attributes.TryGet<float>(name, AttributeDomain.Primitive, out var previous))
            Array.Clear(previous.Values);

        if (_marks.Length < _primitiveCount)
            _marks = new float[_primitiveCount];

        Array.Clear(_marks, 0, _primitiveCount);
        foreach (var (primitive, _) in _capPrimitives)
            _marks[primitive] = 1;

        // Resized first, because the marks of the last update can have another length
        if (_output.Attributes.TryGet<float>(name, AttributeDomain.Primitive, out var marks))
            marks.Resize(_primitiveCount);

        GeometryFaceMarks.Add(_output, name, _marks.AsSpan(0, _primitiveCount));
    }

    private void WriteRimMarks(string name)
    {
        _rimKeys.Clear();
        foreach (var edge in _rim)
            _rimKeys.Add(GetKey(edge.A, edge.B));

        MarkEdges(name, _rimKeys);

        // The same name on points or faces would win over the edges in ops that look there first
        var attributes = _output.Attributes;
        for (var index = attributes.Count - 1; index >= 0; index--)
        {
            var attribute = attributes[index];
            if (attribute.Domain != AttributeDomain.Edge && attribute is GeometryAttribute<float>
                                                         && string.Equals(attribute.Name, name, StringComparison.OrdinalIgnoreCase))
                attributes.Remove(attribute.Name, attribute.Domain);
        }
    }

    /** Marks from earlier ops stay. */
    private void MarkEdges(string name, HashSet<(int, int)> keys)
    {
        var edges = _output.Edges.Edges;
        var values = _output.Attributes.GetOrCreate<float>(name, AttributeDomain.Edge, edges.Length).Values;
        for (var index = 0; index < edges.Length; index++)
        {
            if (keys.Contains((edges[index].PointA, edges[index].PointB)))
                values[index] = 1;
        }
    }
    #endregion

    private Vector3 GetVertexPosition(int vertex) => _cut.Positions[_cut.VertexPoints[vertex]];

    /** Seen from the removed side. */
    private Point2 Project(int vertex)
    {
        var offset = GetVertexPosition(vertex) - _settings.Center;
        return new Point2(Vector3.Dot(offset, _settings.Right), Vector3.Dot(offset, _up));
    }

    private static (int, int) GetKey(int a, int b) => a < b ? (a, b) : (b, a);

    /// <summary>An edge that only one face uses, in the direction of that face.</summary>
    /// <param name="A">Point at VertexA, or the id it shares with others at the same position.</param>
    /// <param name="Part">Of the face, or <see cref="NoPart"/>.</param>
    private readonly record struct RimEdge(int A, int B, int VertexA, int VertexB, int Primitive, int Part);

    /// <param name="Start">Into <see cref="_loopEdges"/>.</param>
    /// <param name="Area">Twice the area. Positive for the outline of an outward-facing surface, negative for its holes.</param>
    /// <param name="Middle">Of the longest edge.</param>
    private readonly record struct Loop(int Start, int Count, int Part, double Area, Point2 Min, Point2 Max, Point2 Middle);

    /// <param name="Start">Into <see cref="_capCorners"/>.</param>
    /// <param name="Neighbor">The primitive it takes the attributes from.</param>
    private readonly record struct Cap(int Start, int Count, int Part, int Neighbor, bool IsFlipped);

    /// <summary>A corner of an outline while holes are joined to it.</summary>
    private readonly record struct Node(int Vertex, Point2 Position, int Previous, int Next);

    /** In double precision, because bridges are searched between points that are nearly in line. */
    private readonly record struct Point2(double X, double Y)
    {
        public static Point2 operator -(Point2 a, Point2 b) => new(a.X - b.X, a.Y - b.Y);
    }

    /// <summary>Gives points at the same position the same id.</summary>
    private sealed class Welder
    {
        public void Clear(float distance)
        {
            _distance = MathF.Max(distance, 1e-12f);
            _positions.Clear();
            _next.Clear();
            _cells.Clear();
        }

        public int GetId(Vector3 position)
        {
            var x = (long)Math.Floor(position.X / (double)_distance);
            var y = (long)Math.Floor(position.Y / (double)_distance);
            var z = (long)Math.Floor(position.Z / (double)_distance);
            for (var dx = -1; dx <= 1; dx++)
            {
                for (var dy = -1; dy <= 1; dy++)
                {
                    for (var dz = -1; dz <= 1; dz++)
                    {
                        for (var id = _cells.GetValueOrDefault((x + dx, y + dy, z + dz), -1); id >= 0; id = _next[id])
                        {
                            if (Vector3.Distance(_positions[id], position) <= _distance)
                                return id;
                        }
                    }
                }
            }

            var newId = _positions.Count;
            _positions.Add(position);
            _next.Add(_cells.GetValueOrDefault((x, y, z), -1));
            _cells[(x, y, z)] = newId;
            return newId;
        }

        private float _distance;
        private readonly List<Vector3> _positions = [];
        private readonly List<int> _next = [];
        private readonly Dictionary<(long, long, long), int> _cells = [];
    }

    /** After all parts, which are numbered from 0. */
    private const int NoPart = int.MaxValue;

    /** Points that split meshes have several times get slightly different positions on the cut. */
    private const float WeldToleranceFactor = 8;

    private Geometry _cut = null!;
    private Settings _settings;
    private Vector3 _up;

    private readonly Welder _welder = new();
    private readonly Dictionary<(int, int), int> _sourceUses = [];
    private readonly Dictionary<(int, int), int> _cutUses = [];
    private readonly List<RimEdge> _onPlane = [];
    private readonly List<RimEdge> _rim = [];
    private readonly HashSet<(int, int)> _rimKeys = [];

    /** Rim edges that aren't part of a new polygon yet. */
    private readonly List<RimEdge> _open = [];
    private readonly Dictionary<(int, int, int), int> _opposites = [];
    private readonly Dictionary<(int Point, int Part), int> _starts = [];
    private readonly List<int> _nextWithSameStart = [];
    private List<bool> _isUsed = [];
    private List<bool> _isInLoop = [];
    private readonly List<int> _loopEdges = [];
    private readonly List<Loop> _loops = [];
    private readonly List<(int Parent, int Loop)> _holes = [];

    private readonly List<Node> _nodes = [];
    private readonly List<int> _holeNodes = [];
    private readonly HashSet<(int, int)> _bridges = [];
    private readonly Comparison<int> _compareNodes;
    private bool _isFlipped;

    /** Vertices of the cut geometry. */
    private readonly List<int> _capCorners = [];
    private readonly List<Cap> _caps = [];
    private readonly Comparison<Cap> _compareCaps;
    private readonly List<(int Primitive, bool IsFlipped)> _capPrimitives = [];

    private int _primitiveCount;
    private int _vertexCount;
    private int[] _primitiveParts = [];
    private int[] _newPrimitiveIndices = [];
    private float[] _marks = [];
    private readonly GeometryAttributeStencil _copyStencil = new();
    private readonly GeometryAttributeStencil _vertexStencil = new();
    private readonly GeometryAttributeStencil _primitiveStencil = new();
    private readonly GeometryEdgeCarrier _edges = new();
    private readonly Geometry _output = new();
}
