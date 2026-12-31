#nullable enable
using System;
using System.Numerics;
using T3.Core.DataTypes;

namespace Lib.Utils;

/// <summary>Counts, positions and selection weights of the elements of one <see cref="Geometry"/> domain.</summary>
internal static class GeometryElements
{
    public static int GetCount(Geometry geometry, AttributeDomain domain)
    {
        return domain switch
                   {
                       AttributeDomain.Point     => geometry.PointCount,
                       AttributeDomain.Vertex    => geometry.VertexCount,
                       AttributeDomain.Primitive => geometry.PrimitiveCount,
                       AttributeDomain.Part      => geometry.Parts.Length,
                       AttributeDomain.Edge      => geometry.Edges.Edges.Length,
                       _                         => 0,
                   };
    }

    /// <summary>Points: their position. Vertices: their point's. Primitives: the mean of their points. Parts: the pivot. Edges: their middle.</summary>
    public static Vector3 GetPosition(Geometry geometry, AttributeDomain domain, int index)
    {
        switch (domain)
        {
            case AttributeDomain.Point:
                return geometry.Positions[index];
            case AttributeDomain.Vertex:
                return geometry.Positions[geometry.VertexPoints[index]];
            case AttributeDomain.Primitive:
                var start = geometry.PrimitiveVertexOffsets[index];
                var end = geometry.PrimitiveVertexOffsets[index + 1];
                if (end == start)
                    return Vector3.Zero;

                var sum = Vector3.Zero;
                for (var vertex = start; vertex < end; vertex++)
                    sum += geometry.Positions[geometry.VertexPoints[vertex]];

                return sum / (end - start);
            case AttributeDomain.Edge:
                var edge = geometry.Edges.Edges[index];
                return (geometry.Positions[edge.PointA] + geometry.Positions[edge.PointB]) * 0.5f;
            default:
                return geometry.Parts[index].Pivot;
        }
    }

    /// <summary>
    /// One weight per element of <paramref name="domain"/> from the named float attribute: taken directly when it is
    /// on the same domain, otherwise through its point weights (an element takes the largest weight of its points).
    /// Vertices take the weight of their primitive or part directly, so the selection doesn't reach neighboring faces.
    /// Edges take the smaller weight of their two points, or the largest of the faces they belong to. Faces take the
    /// largest weight of their edges.
    /// </summary>
    /// <param name="pointWeights">Scratch for the point weights, at least PointCount long.</param>
    /// <returns>False if no such attribute exists; the weights are then all zero.</returns>
    public static bool TryGetWeights(Geometry geometry, AttributeDomain domain, string name, float[] weights, float[] pointWeights)
    {
        var count = GetCount(geometry, domain);
        Array.Clear(weights, 0, count);
        if (geometry.Attributes.TryGet<float>(name, domain, out var direct))
        {
            Array.Copy(direct.Values, weights, Math.Min(count, direct.Values.Length));
            return true;
        }

        if (domain == AttributeDomain.Vertex && TrySpreadToVertices(geometry, name, weights))
            return true;

        if (domain == AttributeDomain.Edge && TrySpreadToEdges(geometry, name, weights))
            return true;

        if (domain is AttributeDomain.Primitive or AttributeDomain.Part && TryCollectFromEdges(geometry, domain, name, weights))
            return true;

        if (!geometry.TryGetPointWeights(name, pointWeights))
            return false;

        switch (domain)
        {
            case AttributeDomain.Point:
                Array.Copy(pointWeights, weights, count);
                break;
            case AttributeDomain.Vertex:
                for (var vertex = 0; vertex < count; vertex++)
                    weights[vertex] = pointWeights[geometry.VertexPoints[vertex]];

                break;
            case AttributeDomain.Primitive:
                for (var primitive = 0; primitive < count; primitive++)
                    weights[primitive] = GetPrimitiveWeight(geometry, primitive, pointWeights);

                break;
            case AttributeDomain.Edge:
                var edges = geometry.Edges.Edges;
                for (var edge = 0; edge < count; edge++)
                    weights[edge] = MathF.Min(pointWeights[edges[edge].PointA], pointWeights[edges[edge].PointB]);

                break;
            case AttributeDomain.Part:
                for (var part = 0; part < count; part++)
                {
                    var range = geometry.Parts[part];
                    for (var primitive = range.PrimitiveStart; primitive < range.PrimitiveStart + range.PrimitiveCount; primitive++)
                        weights[part] = MathF.Max(weights[part], GetPrimitiveWeight(geometry, primitive, pointWeights));
                }

                break;
        }

        return true;
    }

    /// <returns>False if the attribute is on points, or on neither primitives nor parts.</returns>
    private static bool TrySpreadToVertices(Geometry geometry, string name, float[] weights)
    {
        if (geometry.Attributes.TryGet<float>(name, AttributeDomain.Point, out _))
            return false;

        var offsets = geometry.PrimitiveVertexOffsets;
        if (geometry.Attributes.TryGet<float>(name, AttributeDomain.Primitive, out var primitiveWeights))
        {
            for (var primitive = 0; primitive < geometry.PrimitiveCount; primitive++)
                Array.Fill(weights, primitiveWeights.Values[primitive], offsets[primitive], offsets[primitive + 1] - offsets[primitive]);

            return true;
        }

        if (!geometry.Attributes.TryGet<float>(name, AttributeDomain.Part, out var partWeights))
            return false;

        for (var index = 0; index < geometry.Parts.Length; index++)
        {
            var part = geometry.Parts[index];
            var start = offsets[part.PrimitiveStart];
            Array.Fill(weights, partWeights.Values[index], start, offsets[part.PrimitiveStart + part.PrimitiveCount] - start);
        }

        return true;
    }

    /// <returns>False if the attribute is on points or vertices, or on neither primitives nor parts.</returns>
    private static bool TrySpreadToEdges(Geometry geometry, string name, float[] weights)
    {
        if (geometry.Attributes.TryGet<float>(name, AttributeDomain.Point, out _)
            || geometry.Attributes.TryGet<float>(name, AttributeDomain.Vertex, out _))
            return false;

        if (geometry.Attributes.TryGet<float>(name, AttributeDomain.Primitive, out var primitiveWeights))
        {
            for (var primitive = 0; primitive < geometry.PrimitiveCount; primitive++)
                RaiseEdgeWeights(geometry, primitive, primitiveWeights.Values[primitive], weights);

            return true;
        }

        if (!geometry.Attributes.TryGet<float>(name, AttributeDomain.Part, out var partWeights))
            return false;

        for (var index = 0; index < geometry.Parts.Length; index++)
        {
            var part = geometry.Parts[index];
            for (var primitive = part.PrimitiveStart; primitive < part.PrimitiveStart + part.PrimitiveCount; primitive++)
                RaiseEdgeWeights(geometry, primitive, partWeights.Values[index], weights);
        }

        return true;
    }

    private static void RaiseEdgeWeights(Geometry geometry, int primitive, float weight, float[] weights)
    {
        var cornerEdges = geometry.Edges.CornerEdgeIndices;
        for (var vertex = geometry.PrimitiveVertexOffsets[primitive]; vertex < geometry.PrimitiveVertexOffsets[primitive + 1]; vertex++)
        {
            var edge = cornerEdges[vertex];
            if (edge >= 0)
                weights[edge] = MathF.Max(weights[edge], weight);
        }
    }

    /// <returns>False if the attribute isn't on edges only.</returns>
    private static bool TryCollectFromEdges(Geometry geometry, AttributeDomain domain, string name, float[] weights)
    {
        var attributes = geometry.Attributes;
        if (!attributes.TryGet<float>(name, AttributeDomain.Edge, out var edgeWeights)
            || attributes.TryGet<float>(name, AttributeDomain.Point, out _)
            || attributes.TryGet<float>(name, AttributeDomain.Vertex, out _)
            || attributes.TryGet<float>(name, AttributeDomain.Primitive, out _)
            || attributes.TryGet<float>(name, AttributeDomain.Part, out _))
            return false;

        if (domain == AttributeDomain.Primitive)
        {
            for (var primitive = 0; primitive < geometry.PrimitiveCount; primitive++)
                weights[primitive] = GetLargestEdgeWeight(geometry, primitive, edgeWeights.Values);

            return true;
        }

        for (var index = 0; index < geometry.Parts.Length; index++)
        {
            var part = geometry.Parts[index];
            for (var primitive = part.PrimitiveStart; primitive < part.PrimitiveStart + part.PrimitiveCount; primitive++)
                weights[index] = MathF.Max(weights[index], GetLargestEdgeWeight(geometry, primitive, edgeWeights.Values));
        }

        return true;
    }

    private static float GetLargestEdgeWeight(Geometry geometry, int primitive, float[] edgeWeights)
    {
        var weight = 0f;
        var cornerEdges = geometry.Edges.CornerEdgeIndices;
        for (var vertex = geometry.PrimitiveVertexOffsets[primitive]; vertex < geometry.PrimitiveVertexOffsets[primitive + 1]; vertex++)
        {
            var edge = cornerEdges[vertex];
            if (edge >= 0 && edge < edgeWeights.Length)
                weight = MathF.Max(weight, edgeWeights[edge]);
        }

        return weight;
    }

    private static float GetPrimitiveWeight(Geometry geometry, int primitive, float[] pointWeights)
    {
        var weight = 0f;
        for (var vertex = geometry.PrimitiveVertexOffsets[primitive]; vertex < geometry.PrimitiveVertexOffsets[primitive + 1]; vertex++)
            weight = MathF.Max(weight, pointWeights[geometry.VertexPoints[vertex]]);

        return weight;
    }
}
