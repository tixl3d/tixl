#nullable enable
using System;
using System.Collections.Generic;
using System.Numerics;
using CDT;

namespace Lib.Utils;

/// <summary>
/// Triangulates one polygon into corner indices local to it, as a fan or with a constrained Delaunay triangulation
/// (CDT.NET). The Delaunay triangles are built in the plane the face normal points away from, so a concave outline
/// stays inside the face instead of folding over itself. Triangles keep the polygon's winding. One instance per op.
/// </summary>
internal sealed class PolygonTriangulator
{
    /// <summary>Three corner indices per triangle, local to the polygon, valid after a successful call.</summary>
    public List<Int3> Triangles => _triangles;

    /// <summary>Fills <see cref="Triangles"/> with a fan; only valid for convex polygons.</summary>
    public void Fan(int cornerCount)
    {
        _triangles.Clear();
        for (var corner = 1; corner < cornerCount - 1; corner++)
        {
            _triangles.Add(new Int3(0, corner, corner + 1));
        }
    }

    /// <summary>
    /// Fills <see cref="Triangles"/> from a constrained Delaunay triangulation of the polygon's corners
    /// [<paramref name="start"/>, <paramref name="end"/>). Returns false for degenerate or self-intersecting
    /// outlines that CDT cannot constrain; the caller then falls back to <see cref="Fan"/>.
    /// </summary>
    public bool TryDelaunay(Vector3[] positions, int[] vertexPoints, int start, int end)
    {
        _triangles.Clear();
        var faceNormal = GetFaceNormal(positions, vertexPoints, start, end);
        if (faceNormal.LengthSquared() < 1e-20f)
            return false;

        var axis = DominantAxis(faceNormal);
        _vertices.Clear();
        _edges.Clear();
        _cornerOffsets.Clear();
        _pointToVertex.Clear();

        var cornerCount = end - start;
        var first = -1;
        var previous = -1;
        for (var corner = 0; corner < cornerCount; corner++)
        {
            // CDT requires unique vertices, and a polygon can repeat a point
            var point = vertexPoints[start + corner];
            if (!_pointToVertex.TryGetValue(point, out var vertex))
            {
                vertex = _vertices.Count;
                _pointToVertex[point] = vertex;
                _cornerOffsets.Add(corner);
                var projected = Project(positions, vertexPoints, start + corner, axis);
                _vertices.Add(new V2d<double>(projected.X, projected.Y));
            }

            if (first < 0)
                first = vertex;
            if (previous >= 0 && previous != vertex)
                _edges.Add(new Edge(previous, vertex));

            previous = vertex;
        }

        if (first >= 0 && previous >= 0 && previous != first)
            _edges.Add(new Edge(previous, first));

        if (_vertices.Count < 3 || _edges.Count < 3)
            return false;

        try
        {
            var triangulation = new Triangulation<double>();
            triangulation.InsertVertices(_vertices);
            triangulation.InsertEdges(_edges);
            triangulation.EraseOuterTrianglesAndHoles();

            foreach (var triangle in triangulation.Triangles.Span)
            {
                if (triangle.V0 < 0 || triangle.V1 < 0 || triangle.V2 < 0
                    || triangle.V0 >= _cornerOffsets.Count || triangle.V1 >= _cornerOffsets.Count
                    || triangle.V2 >= _cornerOffsets.Count)
                    continue;

                var a = _cornerOffsets[triangle.V0];
                var b = _cornerOffsets[triangle.V1];
                var c = _cornerOffsets[triangle.V2];
                if (!FacesNormal(positions, vertexPoints, start, a, b, c, faceNormal))
                    (b, c) = (c, b);

                _triangles.Add(new Int3(a, b, c));
            }
        }
        catch (Exception)
        {
            _triangles.Clear();
            return false;
        }

        return _triangles.Count > 0;
    }

    /// <summary>Newell's method: robust for non-planar N-gons and for faces without a normal attribute.</summary>
    public static Vector3 GetFaceNormal(Vector3[] positions, int[] vertexPoints, int start, int end)
    {
        var normal = Vector3.Zero;
        for (var corner = start; corner < end; corner++)
        {
            var next = corner + 1 == end ? start : corner + 1;
            var p0 = positions[vertexPoints[corner]];
            var p1 = positions[vertexPoints[next]];
            normal += new Vector3((p0.Y - p1.Y) * (p0.Z + p1.Z),
                                  (p0.Z - p1.Z) * (p0.X + p1.X),
                                  (p0.X - p1.X) * (p0.Y + p1.Y));
        }

        return normal;
    }

    /** The axis the face normal points along most, so projecting away from it keeps the outline's area. */
    public static int DominantAxis(Vector3 normal)
    {
        var x = MathF.Abs(normal.X);
        var y = MathF.Abs(normal.Y);
        var z = MathF.Abs(normal.Z);
        if (x >= y && x >= z)
            return 0;

        return y >= z ? 1 : 2;
    }

    public static Vector2 Project(Vector3[] positions, int[] vertexPoints, int corner, int axis)
    {
        var position = positions[vertexPoints[corner]];
        return axis switch
                   {
                       0 => new Vector2(position.Y, position.Z),
                       1 => new Vector2(position.X, position.Z),
                       _ => new Vector2(position.X, position.Y),
                   };
    }

    private static bool FacesNormal(Vector3[] positions, int[] vertexPoints, int start, int a, int b, int c, Vector3 normal)
    {
        var p0 = positions[vertexPoints[start + a]];
        var p1 = positions[vertexPoints[start + b]];
        var p2 = positions[vertexPoints[start + c]];
        return Vector3.Dot(Vector3.Cross(p1 - p0, p2 - p0), normal) >= 0;
    }

    private readonly List<Int3> _triangles = [];
    private readonly List<V2d<double>> _vertices = [];
    private readonly List<Edge> _edges = [];
    private readonly List<int> _cornerOffsets = [];
    private readonly Dictionary<int, int> _pointToVertex = [];
}
