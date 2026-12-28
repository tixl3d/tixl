#nullable enable
using T3.Core.DataTypes;

namespace T3.Editor.Gui.OutputUi.GeometryViews;

/// <summary>
/// Finds the element of a geometry under the mouse in a rendered view. Faces are hit exactly; points, edges and curves
/// within a few pixels. Elements behind a face are not found, because the view doesn't show them.
/// </summary>
internal readonly struct GeometryPicker
{
    /// <param name="viewMin">Where the view is on screen.</param>
    /// <param name="radius">How many pixels away points, edges and curves can still be hit.</param>
    /// <param name="isValid">False if the matrix can't be inverted, e.g. before the first render.</param>
    internal GeometryPicker(Geometry geometry, in Matrix4x4 worldToClip, Vector2 viewMin, Vector2 viewSize, Vector2 mouse, float radius, out bool isValid)
    {
        _geometry = geometry;
        _worldToClip = worldToClip;
        _viewMin = viewMin;
        _viewSize = viewSize;
        _mouse = mouse;
        _radius = radius;

        isValid = Matrix4x4.Invert(worldToClip, out var clipToWorld);
        var clip = (mouse - viewMin) / viewSize * 2 - Vector2.One;
        var near = Vector4.Transform(new Vector4(clip.X, -clip.Y, 0, 1), clipToWorld);
        var far = Vector4.Transform(new Vector4(clip.X, -clip.Y, 1, 1), clipToWorld);
        _rayOrigin = new Vector3(near.X, near.Y, near.Z) / near.W;
        _rayDirection = Vector3.Normalize(new Vector3(far.X, far.Y, far.Z) / far.W - _rayOrigin);
        isValid &= float.IsFinite(_rayDirection.X) && float.IsFinite(_rayOrigin.X);

        // Without perspective the ray starts far behind the camera, where rounding errors would be larger than small
        // faces. It can start anywhere along its way, so it starts next to the geometry.
        var isOrthographic = worldToClip is { M14: 0, M24: 0, M34: 0 };
        _minDepth = isOrthographic ? float.MinValue : 0;
        if (isOrthographic && geometry.PointCount > 0)
            _rayOrigin += _rayDirection * Vector3.Dot(geometry.Positions[0] - _rayOrigin, _rayDirection);
    }

    /// <returns>The row of the element in the table of the domain, or -1.</returns>
    internal int FindRow(UnifiedGeometryTableModel.Domains domain)
    {
        var face = FindFace(out var faceDepth);
        var nearest = new Nearest { MaxDepth = face >= 0 ? faceDepth + GetHiddenTolerance(faceDepth) : float.MaxValue };
        switch (domain)
        {
            case UnifiedGeometryTableModel.Domains.Points:
                for (var point = 0; point < _geometry.PointCount; point++)
                {
                    TestPoint(ref nearest, point, _geometry.Positions[point]);
                }

                return nearest.Row;

            case UnifiedGeometryTableModel.Domains.Edges:
                var edges = _geometry.Edges.Edges;
                for (var row = 0; row < edges.Length; row++)
                {
                    TestLine(ref nearest, row, _geometry.Positions[edges[row].PointA], _geometry.Positions[edges[row].PointB]);
                }

                return nearest.Row;

            case UnifiedGeometryTableModel.Domains.Vertices:
                return FindNearestCorner(FindPrimitive(ref nearest, face));

            case UnifiedGeometryTableModel.Domains.Primitives:
                return FindPrimitive(ref nearest, face);

            default:
                return FindPart(FindPrimitive(ref nearest, face));
        }
    }

    private struct Nearest
    {
        public Nearest()
        {
        }

        public int Row = -1;
        public float MaxDepth = float.MaxValue;
        public float Distance = float.MaxValue;
        public float Depth = float.MaxValue;
    }

    /** Curves win over the face below them, because they are much harder to hit. */
    private int FindPrimitive(ref Nearest nearest, int face)
    {
        foreach (var curve in _geometry.Curves)
        {
            for (var segment = 0; segment < curve.SegmentCount; segment++)
            {
                var previous = curve.Evaluate(segment, 0);
                for (var step = 1; step <= CurveSteps; step++)
                {
                    var current = curve.Evaluate(segment, step / (float)CurveSteps);
                    TestLine(ref nearest, curve.PrimitiveIndex, previous, current);
                    previous = current;
                }
            }
        }

        return nearest.Row >= 0 ? nearest.Row : face;
    }

    private int FindNearestCorner(int primitive)
    {
        if (primitive < 0)
            return -1;

        var nearestVertex = -1;
        var nearestDistance = float.MaxValue;
        for (var vertex = _geometry.PrimitiveVertexOffsets[primitive]; vertex < _geometry.PrimitiveVertexOffsets[primitive + 1]; vertex++)
        {
            if (!TryProject(_geometry.Positions[_geometry.VertexPoints[vertex]], out var screenPosition, out _))
                continue;

            var distance = Vector2.DistanceSquared(screenPosition, _mouse);
            if (distance >= nearestDistance)
                continue;

            nearestDistance = distance;
            nearestVertex = vertex;
        }

        return nearestVertex;
    }

    private int FindPart(int primitive)
    {
        if (primitive < 0)
            return -1;

        for (var index = 0; index < _geometry.Parts.Length; index++)
        {
            var part = _geometry.Parts[index];
            if (primitive >= part.PrimitiveStart && primitive < part.PrimitiveStart + part.PrimitiveCount)
                return index;
        }

        return -1;
    }

    /// <summary>
    /// Counts how often the triangles of a fan around the first corner cover the ray, with their direction. In the
    /// notches of a concave face they cancel each other out.
    /// </summary>
    private int FindFace(out float nearestDepth)
    {
        nearestDepth = float.MaxValue;
        var nearestFace = -1;
        foreach (var polygon in _geometry.Polygons)
        {
            var count = polygon.VertexCount;
            if (count < 3)
                continue;

            var first = polygon.GetPosition(0) - _rayOrigin;
            var previous = polygon.GetPosition(1) - _rayOrigin;
            var winding = 0;
            var depth = 0f;
            for (var corner = 2; corner < count; corner++)
            {
                var current = polygon.GetPosition(corner) - _rayOrigin;
                var direction = GetHitDirection(first, previous, current, out var triangleDepth);
                if (direction != 0)
                {
                    winding += direction;
                    depth = triangleDepth;
                }

                previous = current;
            }

            if (winding == 0 || depth <= _minDepth || depth >= nearestDepth)
                continue;

            nearestDepth = depth;
            nearestFace = polygon.PrimitiveIndex;
        }

        return nearestFace;
    }

    /** 1 or -1 for the two sides of a triangle, 0 if the ray misses it. Positions are relative to the ray's origin. */
    private int GetHitDirection(Vector3 a, Vector3 b, Vector3 c, out float depth)
    {
        // Relative to the triangle's edges, which stays precise for small triangles far away
        var edgeB = b - a;
        var edgeC = c - a;
        var acrossC = Vector3.Cross(_rayDirection, edgeC);
        var determinant = Vector3.Dot(edgeB, acrossC);
        depth = 0;
        if (determinant == 0)
            return 0;

        var acrossB = Vector3.Cross(-a, edgeB);
        var weightB = Vector3.Dot(-a, acrossC) / determinant;
        var weightC = Vector3.Dot(_rayDirection, acrossB) / determinant;

        // Neighbors in the fan share the edge from the first corner, which must count for only one of them
        if (weightB <= 0 || weightC < 0 || weightB + weightC > 1)
            return 0;

        depth = Vector3.Dot(edgeC, acrossB) / determinant;
        return determinant > 0 ? 1 : -1;
    }

    private void TestPoint(ref Nearest nearest, int row, Vector3 position)
    {
        if (TryProject(position, out var screenPosition, out _))
            Test(ref nearest, row, screenPosition, position);
    }

    private void TestLine(ref Nearest nearest, int row, Vector3 a, Vector3 b)
    {
        if (!TryProject(a, out var screenA, out var clipWA) || !TryProject(b, out var screenB, out var clipWB))
            return;

        var line = screenB - screenA;
        var lengthSquared = line.LengthSquared();
        float along;
        if (lengthSquared < 0.25f)
        {
            // Pointing at the viewer, as edges often do without perspective: the front end counts
            along = Vector3.Dot(b - a, _rayDirection) < 0 ? 1 : 0;
        }
        else
        {
            along = Math.Clamp(Vector2.Dot(_mouse - screenA, line) / lengthSquared, 0, 1);
        }

        // Equal steps on screen aren't equal steps in space
        var alongInSpace = along * clipWA / (along * clipWA + (1 - along) * clipWB);
        Test(ref nearest, row, screenA + line * along, Vector3.Lerp(a, b, alongInSpace));
    }

    private void Test(ref Nearest nearest, int row, Vector2 screenPosition, Vector3 position)
    {
        var distance = Vector2.Distance(screenPosition, _mouse);
        if (distance > _radius)
            return;

        var depth = Vector3.Dot(position - _rayOrigin, _rayDirection);
        if (depth > nearest.MaxDepth)
            return;

        // Of elements at the same place on screen, the front one counts, unless they meet there
        var isBehindOrInFront = MathF.Abs(distance - nearest.Distance) < 1
                                && MathF.Abs(depth - nearest.Depth) > GetUnitsPerPixel(depth);
        if (isBehindOrInFront ? depth > nearest.Depth : distance >= nearest.Distance)
            return;

        nearest.Row = row;
        nearest.Distance = distance;
        nearest.Depth = depth;
    }

    /** Elements on the rim of a sloped face are a little deeper than the face under the mouse, by about their distance from it. */
    private float GetHiddenTolerance(float faceDepth) => 2 * _radius * GetUnitsPerPixel(faceDepth);

    private float GetUnitsPerPixel(float depth)
    {
        var clipW = Vector4.Transform(new Vector4(_rayOrigin + _rayDirection * depth, 1), _worldToClip).W;
        var clipPerUnit = new Vector3(_worldToClip.M12, _worldToClip.M22, _worldToClip.M32).Length();
        return 2 * clipW / (_viewSize.Y * clipPerUnit);
    }

    private bool TryProject(Vector3 position, out Vector2 screenPosition, out float clipW)
    {
        var clip = Vector4.Transform(new Vector4(position, 1), _worldToClip);
        clipW = clip.W;
        screenPosition = _viewMin + new Vector2(clip.X / clip.W + 1, 1 - clip.Y / clip.W) * 0.5f * _viewSize;
        return clipW > 0.00001f;
    }

    private const int CurveSteps = 8;

    private readonly Geometry _geometry;
    private readonly Matrix4x4 _worldToClip;
    private readonly Vector2 _viewMin;
    private readonly Vector2 _viewSize;
    private readonly Vector2 _mouse;
    private readonly float _radius;
    private readonly Vector3 _rayOrigin;
    private readonly Vector3 _rayDirection;
    private readonly float _minDepth;
}
