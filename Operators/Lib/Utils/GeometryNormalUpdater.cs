#nullable enable
using System;
using System.Numerics;
using T3.Core.DataTypes;

namespace Lib.Utils;

/// <summary>
/// Recomputes vertex normals after points moved. Edges stay smooth or hard as they were: at each point, faces that had
/// the same normal before share one again. Reuse one per op.
/// </summary>
internal sealed class GeometryNormalUpdater
{
    /// <param name="moved">Same topology as <paramref name="source"/>, with the new positions.</param>
    /// <returns>This instance's own attribute, reused by the next call.</returns>
    public GeometryAttribute<Vector3> Update(Geometry source, GeometryAttribute<Vector3> sourceNormals, Geometry moved)
    {
        CollectPointVertices(source);
        CollectFaceNormals(moved);

        var vertexCount = source.VertexCount;
        _normals.Resize(vertexCount);
        for (var point = 0; point < source.PointCount; point++)
        {
            var end = _vertexStarts[point + 1];
            for (var index = _vertexStarts[point]; index < end; index++)
            {
                var vertex = _pointVertices[index];
                var before = sourceNormals.Values[vertex];
                var sum = Vector3.Zero;
                for (var other = _vertexStarts[point]; other < end; other++)
                {
                    if (Vector3.DistanceSquared(sourceNormals.Values[_pointVertices[other]], before) < SameNormalDistanceSquared)
                        sum += _faceNormals[_pointVertices[other]];
                }

                _normals.Values[vertex] = sum.LengthSquared() > 1e-20f ? Vector3.Normalize(sum) : before;
            }
        }

        return _normals;
    }

    /** The vertices of each point, one point after the other. */
    private void CollectPointVertices(Geometry geometry)
    {
        var pointCount = geometry.PointCount;
        var vertexCount = geometry.VertexCount;
        if (_vertexStarts.Length < pointCount + 1)
            _vertexStarts = new int[pointCount + 1];

        if (_pointVertices.Length < vertexCount)
        {
            _pointVertices = new int[vertexCount];
            _faceNormals = new Vector3[vertexCount];
        }

        Array.Clear(_vertexStarts, 0, pointCount + 1);
        for (var vertex = 0; vertex < vertexCount; vertex++)
            _vertexStarts[geometry.VertexPoints[vertex]]++;

        var end = 0;
        for (var point = 0; point < pointCount; point++)
        {
            end += _vertexStarts[point];
            _vertexStarts[point] = end;
        }

        // Filling from the back moves every start from the end of its range to the beginning
        _vertexStarts[pointCount] = end;
        for (var vertex = vertexCount - 1; vertex >= 0; vertex--)
            _pointVertices[--_vertexStarts[geometry.VertexPoints[vertex]]] = vertex;
    }

    /** Per vertex the normal of its face, scaled by area so large faces count more. Zero for curves, which keep their normals. */
    private void CollectFaceNormals(Geometry geometry)
    {
        for (var primitive = 0; primitive < geometry.PrimitiveCount; primitive++)
        {
            var start = geometry.PrimitiveVertexOffsets[primitive];
            var end = geometry.PrimitiveVertexOffsets[primitive + 1];
            var normal = geometry.PrimitiveKind[primitive] == PrimitiveKinds.Polygon
                             ? PolygonTriangulator.GetFaceNormal(geometry.Positions, geometry.VertexPoints, start, end)
                             : Vector3.Zero;
            Array.Fill(_faceNormals, normal, start, end - start);
        }
    }

    private const float SameNormalDistanceSquared = 1e-4f;

    private readonly GeometryAttribute<Vector3> _normals = new(GeometryAttributeNames.Normal, AttributeDomain.Vertex, 0);
    private int[] _vertexStarts = [];
    private int[] _pointVertices = [];
    private Vector3[] _faceNormals = [];
}
