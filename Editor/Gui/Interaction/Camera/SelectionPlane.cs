#nullable enable
using T3.Core.DataTypes;

namespace T3.Editor.Gui.Interaction.Camera;

/// <summary>
/// The plane of the elements selected in an output's table, for looking straight at them and drawing the grid there.
/// </summary>
internal static class SelectionPlane
{
    /// <summary>The selected elements of the output drawn last, or null. Set while drawing, so callers clear it before.</summary>
    internal static Geometry? SelectedElements;

    /// <summary>
    /// Selected polygons and closed curves give their area-weighted normal. Anything else, like edges and points, gives
    /// the plane through its points that are farthest apart, facing <paramref name="viewerPosition"/>.
    /// </summary>
    /// <returns>False if the selection has no plane, like a single edge or all faces of a cube.</returns>
    internal static bool TryCompute(Geometry elements, Vector3 viewerPosition, out Vector3 center, out Vector3 normal)
    {
        if (TryComputeFromFaces(elements, out center, out normal, out var hasFaces))
            return true;

        return !hasFaces && TryComputeFromPoints(elements.Positions, viewerPosition, out center, out normal);
    }

    /// <summary>A grid in the plane: X to the right of a viewer looking straight at it, Y along the normal.</summary>
    internal static Matrix4x4 GetGridToWorld(Vector3 center, Vector3 normal)
    {
        // Straight up or down, like the floor, there is no horizontal direction to prefer
        var right = Vector3.Cross(Vector3.UnitY, normal);
        right = right.LengthSquared() > 0.00001f ? Vector3.Normalize(right) : Vector3.UnitX;
        var forward = Vector3.Cross(right, normal);
        return new Matrix4x4(right.X, right.Y, right.Z, 0,
                             normal.X, normal.Y, normal.Z, 0,
                             forward.X, forward.Y, forward.Z, 0,
                             center.X, center.Y, center.Z, 1);
    }

    private static bool TryComputeFromFaces(Geometry elements, out Vector3 center, out Vector3 normal, out bool hasFaces)
    {
        center = Vector3.Zero;
        var normalSum = Vector3.Zero;
        var areaSum = 0f;
        for (var primitive = 0; primitive < elements.PrimitiveCount; primitive++)
        {
            if (elements.PrimitiveKind[primitive] == PrimitiveKinds.Curve && !elements.PrimitiveClosed[primitive])
                continue;

            var start = elements.PrimitiveVertexOffsets[primitive];
            var end = elements.PrimitiveVertexOffsets[primitive + 1];
            if (end - start < 3)
                continue;

            // Around the first corner rather than the origin, which would lose precision far away from it
            var first = elements.Positions[elements.VertexPoints[start]];
            var faceNormal = Vector3.Zero;
            var pointSum = Vector3.Zero;
            var previous = elements.Positions[elements.VertexPoints[end - 1]] - first;
            for (var vertex = start; vertex < end; vertex++)
            {
                var current = elements.Positions[elements.VertexPoints[vertex]] - first;
                faceNormal += Vector3.Cross(previous, current);
                pointSum += current;
                previous = current;
            }

            var area = faceNormal.Length();
            normalSum += faceNormal;
            areaSum += area;
            center += (first + pointSum / (end - start)) * area;
        }

        hasFaces = areaSum > 0;
        var length = normalSum.Length();
        if (!hasFaces || length < areaSum * MinSharedDirection)
        {
            normal = Vector3.Zero;
            return false;
        }

        center /= areaSum;
        normal = normalSum / length;
        return true;
    }

    private static bool TryComputeFromPoints(Vector3[] points, Vector3 viewerPosition, out Vector3 center, out Vector3 normal)
    {
        center = Vector3.Zero;
        normal = Vector3.Zero;
        if (points.Length < 3)
            return false;

        foreach (var point in points)
        {
            center += point / points.Length;
        }

        var start = FindFarthest(points, center);
        var end = FindFarthest(points, start);
        var line = end - start;
        var largest = 0f;
        foreach (var point in points)
        {
            var candidate = Vector3.Cross(line, point - start);
            if (candidate.Length() <= largest)
                continue;

            largest = candidate.Length();
            normal = candidate;
        }

        if (largest <= line.LengthSquared() * MinTriangleHeight)
            return false;

        normal /= largest;
        if (Vector3.Dot(normal, viewerPosition - center) < 0)
            normal = -normal;

        return true;
    }

    private static Vector3 FindFarthest(Vector3[] points, Vector3 from)
    {
        var farthest = from;
        var largest = -1f;
        foreach (var point in points)
        {
            var distance = Vector3.DistanceSquared(point, from);
            if (distance <= largest)
                continue;

            largest = distance;
            farthest = point;
        }

        return farthest;
    }

    /** Below this, the faces point away from each other so much that their average is arbitrary. */
    private const float MinSharedDirection = 0.01f;

    /** Relative to the longest side; flatter points count as lying on one line. */
    private const float MinTriangleHeight = 0.0001f;
}
