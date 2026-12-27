#nullable enable
using System.Threading;

namespace Lib.Utils;

/// <summary>
/// Shrinks or grows a group of connected faces so that its border keeps the same distance to the original everywhere,
/// like a bevel, while scaling around the center gives long shapes a wider border at their short ends. Points between
/// two corners keep their relative position, and points inside follow the border. Works in the plane of the
/// group's normal; the height above it scales around the center.
/// </summary>
internal sealed class GeometryBorderInset
{
    /// <summary>
    /// Calculates the positions for a list of insets. The border stops where the narrowest part closes.
    /// Returns false if the group has no usable border, for example because it is closed.
    /// </summary>
    /// <param name="insets">Distances that the border moves in; negative ones widen the group.</param>
    /// <param name="borderEdges">Indices into <paramref name="positions"/>, with the faces on the left.</param>
    /// <param name="results">The positions for the first inset, followed by those for the next one.</param>
    /// <param name="mergedPoints">In the same order, the index of the point that each one is merged into, or its own.</param>
    public bool TryCompute(List<Vector3> positions, List<(int From, int To)> borderEdges, Vector3 center, Vector3 normal, List<float> insets,
                           List<Vector3> results, List<int> mergedPoints)
    {
        results.Clear();
        mergedPoints.Clear();
        if (normal == Vector3.Zero || borderEdges.Count < 3)
            return false;

        _positions = positions;
        _centerHeight = Vector3.Dot(center, normal);
        _normal = normal;
        CollectLoops(borderEdges);
        if (!TryCollectCorners())
            return false;

        FillSkeleton(isGrowing: false);
        var closingDistance = _skeleton.Limit(float.PositiveInfinity, normal, CancellationToken.None);
        if (!float.IsFinite(closingDistance) || closingDistance <= 0)
            return false;

        _sizes.Clear();
        foreach (var inset in insets)
            _sizes.Add(MathF.Max(1 - inset / closingDistance, 0));

        for (var index = 0; index < insets.Count * positions.Count; index++)
        {
            results.Add(positions[index % positions.Count]);
            mergedPoints.Add(index % positions.Count);
        }

        CollectInnerPoints();
        AddSizes(closingDistance, isGrowing: false, results, mergedPoints);
        AddSizes(closingDistance, isGrowing: true, results, mergedPoints);
        return true;
    }

    /// <summary>Per inset of the last call, the size that is left: 1 is the original, 0 where the narrowest part closes.</summary>
    public List<float> Sizes => _sizes;

    /// <summary>Connects the border edges to loops: the outline and its holes.</summary>
    private void CollectLoops(List<(int From, int To)> borderEdges)
    {
        _firstEdges.Clear();
        _nextEdges.Clear();
        for (var edge = 0; edge < borderEdges.Count; edge++)
        {
            var from = borderEdges[edge].From;
            _nextEdges.Add(_firstEdges.GetValueOrDefault(from, -1));
            _firstEdges[from] = edge;
        }

        _isEdgeUsed.Clear();
        for (var edge = 0; edge < borderEdges.Count; edge++)
            _isEdgeUsed.Add(false);

        _loopPoints.Clear();
        _loopStarts.Clear();
        _loopStarts.Add(0);
        for (var firstEdge = 0; firstEdge < borderEdges.Count; firstEdge++)
        {
            if (_isEdgeUsed[firstEdge])
                continue;

            for (var edge = firstEdge; edge >= 0; edge = FindNextEdge(borderEdges, edge))
            {
                _isEdgeUsed[edge] = true;
                _loopPoints.Add(borderEdges[edge].From);
            }

            _loopStarts.Add(_loopPoints.Count);
        }
    }

    private int FindNextEdge(List<(int From, int To)> borderEdges, int edge)
    {
        var (from, to) = borderEdges[edge];
        var direction = _positions[to] - _positions[from];
        var bestEdge = -1;
        var bestTurn = float.NegativeInfinity;
        for (var candidate = _firstEdges.GetValueOrDefault(to, -1); candidate >= 0; candidate = _nextEdges[candidate])
        {
            if (_isEdgeUsed[candidate])
                continue;

            // Where a border touches itself, the leftmost turn stays at the same faces
            var nextDirection = _positions[borderEdges[candidate].To] - _positions[to];
            var turn = MathF.Atan2(Cross(direction, nextDirection), Dot(direction, nextDirection));
            if (turn <= bestTurn)
                continue;

            bestTurn = turn;
            bestEdge = candidate;
        }

        return bestEdge;
    }

    /// <summary>Finds the loop points where the border turns; the others only divide a straight side.</summary>
    private bool TryCollectCorners()
    {
        _corners.Clear();
        _cornerLoopStarts.Clear();
        _cornerLoopStarts.Add(0);
        for (var loop = 0; loop < _loopStarts.Count - 1; loop++)
        {
            var start = _loopStarts[loop];
            var count = _loopStarts[loop + 1] - start;
            var firstCorner = _corners.Count;
            for (var index = 0; index < count; index++)
            {
                var position = _positions[_loopPoints[start + index]];
                var incoming = Flatten(position - _positions[_loopPoints[start + (index + count - 1) % count]]);
                var outgoing = Flatten(_positions[_loopPoints[start + (index + 1) % count]] - position);
                var turn = MathF.Atan2(Cross(incoming, outgoing), Dot(incoming, outgoing));
                if (MathF.Abs(turn) > MinCornerAngle)
                    _corners.Add(start + index);
            }

            if (_corners.Count - firstCorner < 3)
                return false;

            _cornerLoopStarts.Add(_corners.Count);
        }

        return _corners.Count > 0;
    }

    /// <summary>Growing is the inset of the area around the group, so its edges run backwards.</summary>
    private void FillSkeleton(bool isGrowing)
    {
        _skeleton.Clear();
        for (var loop = 0; loop < _cornerLoopStarts.Count - 1; loop++)
        {
            var start = _cornerLoopStarts[loop];
            var count = _cornerLoopStarts[loop + 1] - start;
            for (var index = 0; index < count; index++)
            {
                var previous = start + (index + count - 1) % count;
                var next = start + (index + 1) % count;
                var position = Flatten(GetCornerPosition(start + index));
                var previousNormal = StraightSkeletonInset.EdgeInwardNormal(Flatten(GetCornerPosition(previous)), position, _normal);
                var nextNormal = StraightSkeletonInset.EdgeInwardNormal(position, Flatten(GetCornerPosition(next)), _normal);
                if (isGrowing)
                {
                    (previous, next) = (next, previous);
                    (previousNormal, nextNormal) = (-nextNormal, -previousNormal);
                }

                _skeleton.Add(new StraightSkeletonInset.Vertex(position, StraightSkeletonInset.MiterVelocity(previousNormal, nextNormal),
                                                               previousNormal, nextNormal, previous, next));
            }
        }
    }

    private void AddSizes(float closingDistance, bool isGrowing, List<Vector3> results, List<int> mergedPoints)
    {
        _sortedSizes.Clear();
        for (var index = 0; index < _sizes.Count; index++)
        {
            if (isGrowing ? _sizes[index] > 1 : _sizes[index] < 1)
                _sortedSizes.Add((MathF.Abs(1 - _sizes[index]) * closingDistance, index));
        }

        if (_sortedSizes.Count == 0)
            return;

        // The skeleton only moves forward, so all sizes need a single pass
        _sortedSizes.Sort();
        FillSkeleton(isGrowing);
        var reachedDistance = 0f;
        var isBlocked = false;
        foreach (var (distance, sizeIndex) in _sortedSizes)
        {
            if (!isBlocked)
            {
                // Shrinking never goes beyond the closing distance, so only growing can be blocked, e.g. by a closed hole
                var limit = _skeleton.Limit(distance, _normal, CancellationToken.None);
                isBlocked = isGrowing && limit < distance;
                reachedDistance = isBlocked ? MathF.Max(reachedDistance, limit) : distance;
            }

            WritePositions(reachedDistance, _sizes[sizeIndex], distance >= closingDistance && !isGrowing, sizeIndex * _positions.Count, results);
            CollectMergedPoints(sizeIndex * _positions.Count, mergedPoints);
        }
    }

    /// <param name="distance">How far the border has moved.</param>
    /// <param name="isClosed">Whether the narrowest part has closed.</param>
    private void WritePositions(float distance, float size, bool isClosed, int resultStart, List<Vector3> results)
    {
        _cornerTargets.Clear();
        for (var corner = 0; corner < _corners.Count; corner++)
        {
            var vertex = _skeleton[_skeleton.ResolveSlot(corner)];
            _cornerTargets.Add(vertex.Origin + vertex.Velocity * distance);
        }

        if (isClosed)
            MergeCornerTargets(distance * MergeDistanceFactor);

        for (var index = 0; index < _positions.Count; index++)
            _borderUses[index] = 0;

        for (var loop = 0; loop < _cornerLoopStarts.Count - 1; loop++)
        {
            for (var corner = _cornerLoopStarts[loop]; corner < _cornerLoopStarts[loop + 1]; corner++)
                WriteSide(loop, corner, resultStart, results);
        }

        foreach (var point in _innerPoints)
            results[resultStart + point] = _positions[point] + GetInnerOffset(_positions[point]);

        for (var point = 0; point < _positions.Count; point++)
        {
            var height = _centerHeight + (Vector3.Dot(_positions[point], _normal) - _centerHeight) * size;
            results[resultStart + point] = Flatten(results[resultStart + point]) + _normal * height;
        }
    }

    /// <summary>Where the shape closes, neighboring corners meet at one point only up to rounding errors.</summary>
    private void MergeCornerTargets(float maxDistance)
    {
        for (var loop = 0; loop < _cornerLoopStarts.Count - 1; loop++)
        {
            var first = _cornerLoopStarts[loop];
            var last = _cornerLoopStarts[loop + 1] - 1;
            for (var corner = first + 1; corner <= last; corner++)
            {
                if (Vector3.DistanceSquared(_cornerTargets[corner], _cornerTargets[corner - 1]) <= maxDistance * maxDistance)
                    _cornerTargets[corner] = _cornerTargets[corner - 1];
            }

            var lastTarget = _cornerTargets[last];
            if (Vector3.DistanceSquared(lastTarget, _cornerTargets[first]) > maxDistance * maxDistance)
                continue;

            for (var corner = last; corner > first && _cornerTargets[corner] == lastTarget; corner--)
                _cornerTargets[corner] = _cornerTargets[first];
        }
    }

    /// <summary>Neighboring corners at the same position become one point, so the short side between them disappears.</summary>
    private void CollectMergedPoints(int resultStart, List<int> mergedPoints)
    {
        for (var loop = 0; loop < _cornerLoopStarts.Count - 1; loop++)
        {
            var first = _cornerLoopStarts[loop];
            var count = _cornerLoopStarts[loop + 1] - first;

            // Start after a side that remains, so each run of merged corners is visited in one go
            var runStart = 0;
            while (runStart < count && _cornerTargets[first + runStart] == _cornerTargets[first + (runStart + count - 1) % count])
                runStart++;

            var isPoint = runStart == count;
            var target = _loopPoints[_corners[first + runStart % count]];
            for (var step = 0; step < count; step++)
            {
                var corner = first + (runStart + step) % count;
                var isMerged = isPoint || step > 0 && _cornerTargets[corner] == _cornerTargets[first + (runStart + step - 1) % count];
                if (!isMerged)
                    target = _loopPoints[_corners[corner]];

                var isSideMerged = _cornerTargets[corner] == _cornerTargets[GetNextCorner(loop, corner)];
                var loopStart = _loopStarts[loop];
                var loopCount = _loopStarts[loop + 1] - loopStart;
                var index = _corners[corner];
                do
                {
                    // Points where the border touches itself belong to several corners and stay separate
                    if (_borderUses[_loopPoints[index]] == 1 && _borderUses[target] == 1)
                        mergedPoints[resultStart + _loopPoints[index]] = target;

                    index = loopStart + (index + 1 - loopStart) % loopCount;
                } while (isSideMerged && index != _corners[GetNextCorner(loop, corner)]);
            }

            if (!isPoint || _cornerLoopStarts.Count != 2)
                continue;

            foreach (var point in _innerPoints)
                mergedPoints[resultStart + point] = target;
        }
    }

    /// <summary>Writes a corner and the points that divide the straight side after it.</summary>
    private void WriteSide(int loop, int corner, int resultStart, List<Vector3> results)
    {
        var loopStart = _loopStarts[loop];
        var loopCount = _loopStarts[loop + 1] - loopStart;
        var nextCorner = GetNextCorner(loop, corner);
        var from = Flatten(GetCornerPosition(corner));
        var to = Flatten(GetCornerPosition(nextCorner));
        var side = to - from;
        var lengthSquared = side.LengthSquared();
        var fromTarget = _cornerTargets[corner];
        var toTarget = _cornerTargets[nextCorner];

        for (var index = _corners[corner]; index != _corners[nextCorner]; index = loopStart + (index + 1 - loopStart) % loopCount)
        {
            var point = _loopPoints[index];
            var position = Flatten(_positions[point]);
            var target = fromTarget;
            if (index != _corners[corner] && fromTarget != toTarget)
            {
                var along = lengthSquared > 0 ? Math.Clamp(Vector3.Dot(position - from, side) / lengthSquared, 0, 1) : 0;
                target = position + Vector3.Lerp(fromTarget - from, toTarget - to, along);
            }

            // A point where the border touches itself belongs to several corners
            var uses = _borderUses[point]++;
            results[resultStart + point] = uses == 0 ? target : (results[resultStart + point] * uses + target) / (uses + 1);
        }
    }

    /// <summary>Movement of the border at a point inside, interpolated with mean value coordinates.</summary>
    private Vector3 GetInnerOffset(Vector3 position)
    {
        var offsetSum = Vector3.Zero;
        var weightSum = 0f;
        for (var loop = 0; loop < _cornerLoopStarts.Count - 1; loop++)
        {
            for (var corner = _cornerLoopStarts[loop]; corner < _cornerLoopStarts[loop + 1]; corner++)
            {
                var nextCorner = GetNextCorner(loop, corner);
                var a = Flatten(GetCornerPosition(corner) - position);
                var b = Flatten(GetCornerPosition(nextCorner) - position);
                var lengthA = a.Length();
                var lengthB = b.Length();
                var offsetA = _cornerTargets[corner] - Flatten(GetCornerPosition(corner));
                var offsetB = _cornerTargets[nextCorner] - Flatten(GetCornerPosition(nextCorner));
                var denominator = lengthA * lengthB + Vector3.Dot(a, b);

                // Directly on the border, one side decides
                if (denominator <= 1e-6f * lengthA * lengthB)
                    return Vector3.Lerp(offsetA, offsetB, lengthA + lengthB > 0 ? lengthA / (lengthA + lengthB) : 0);

                var halfAngleTangent = Cross(a, b) / denominator;
                offsetSum += offsetA * (halfAngleTangent / lengthA) + offsetB * (halfAngleTangent / lengthB);
                weightSum += halfAngleTangent / lengthA + halfAngleTangent / lengthB;
            }
        }

        return MathF.Abs(weightSum) > 1e-12f ? offsetSum / weightSum : Vector3.Zero;
    }

    private void CollectInnerPoints()
    {
        if (_borderUses.Length < _positions.Count)
            _borderUses = new int[_positions.Count];

        Array.Clear(_borderUses, 0, _positions.Count);
        foreach (var point in _loopPoints)
            _borderUses[point]++;

        _innerPoints.Clear();
        for (var point = 0; point < _positions.Count; point++)
        {
            if (_borderUses[point] == 0)
                _innerPoints.Add(point);
        }
    }

    private int GetNextCorner(int loop, int corner) => corner + 1 < _cornerLoopStarts[loop + 1] ? corner + 1 : _cornerLoopStarts[loop];
    private Vector3 GetCornerPosition(int corner) => _positions[_loopPoints[_corners[corner]]];
    private Vector3 Flatten(Vector3 vector) => vector - _normal * Vector3.Dot(vector, _normal);
    private float Cross(Vector3 a, Vector3 b) => Vector3.Dot(Vector3.Cross(a, b), _normal);
    private float Dot(Vector3 a, Vector3 b) => Vector3.Dot(Flatten(a), Flatten(b));

    /** In radians. Flatter points slide along their side instead of stopping the inset when a neighbor reaches them. */
    private const float MinCornerAngle = 1e-3f;

    private const float MergeDistanceFactor = 1e-3f;

    private readonly StraightSkeletonInset _skeleton = new();
    private List<Vector3> _positions = [];
    private Vector3 _normal;
    private float _centerHeight;
    private readonly List<float> _sizes = [];

    /** Per point its last border edge, and per border edge the one before it at the same point, or -1. */
    private readonly Dictionary<int, int> _firstEdges = [];

    private readonly List<int> _nextEdges = [];
    private readonly List<bool> _isEdgeUsed = [];

    private readonly List<int> _loopPoints = [];
    private readonly List<int> _loopStarts = [];

    /** Indices into the loop points. */
    private readonly List<int> _corners = [];

    private readonly List<int> _cornerLoopStarts = [];
    private readonly List<Vector3> _cornerTargets = [];
    private readonly List<int> _innerPoints = [];
    private int[] _borderUses = [];
    private readonly List<(float Distance, int SizeIndex)> _sortedSizes = [];
}
