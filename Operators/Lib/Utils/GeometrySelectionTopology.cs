#nullable enable
using System;
using T3.Core.DataTypes;

namespace Lib.Utils;

/// <summary>
/// Spreads selection weights over the elements of a geometry: to neighbors of the same kind (<see cref="Grow"/>) or to
/// the elements of another domain (<see cref="Convert"/>). Weights between 0 and 1 are kept. Reuse one per op.
/// </summary>
internal sealed class GeometrySelectionTopology
{
    /// <summary>What two neighbors have in common.</summary>
    public enum Connections
    {
        Edges,
        Corners,
    }

    /// <summary>Which elements a converted selection includes.</summary>
    public enum Rules
    {
        Touching,
        FullyInside,
        Border,
    }

    /// <summary>The float attribute of that name, on points, vertices, primitives, parts or edges, in this order.</summary>
    public static GeometryAttribute<float>? FindWeights(Geometry geometry, string name)
    {
        foreach (var domain in _lookupOrder)
        {
            if (geometry.Attributes.TryGet<float>(name, domain, out var attribute))
                return attribute;
        }

        return null;
    }

    /// <param name="steps">Negative values shrink the selection.</param>
    public void Grow(Geometry geometry, AttributeDomain domain, float[] weights, int count, int steps, Connections connection)
    {
        if (domain == AttributeDomain.Part)
            return;

        // Shrinking is growing what isn't selected
        var isShrinking = steps < 0;
        if (isShrinking)
            Negate(weights, count);

        EnsureLength(ref _grown, count);
        for (var step = Math.Abs((long)steps); step > 0; step--)
        {
            Array.Copy(weights, _grown, count);
            switch (domain)
            {
                case AttributeDomain.Point:
                    GrowPoints(geometry, weights, connection);
                    break;
                case AttributeDomain.Vertex:
                    GrowVertices(geometry, weights, connection);
                    break;
                case AttributeDomain.Primitive:
                    GrowPrimitives(geometry, weights, connection);
                    break;
                case AttributeDomain.Edge:
                    GrowEdges(geometry, weights, connection);
                    break;
            }

            if (_grown.AsSpan(0, count).SequenceEqual(weights.AsSpan(0, count)))
                break;

            Array.Copy(_grown, weights, count);
        }

        if (isShrinking)
            Negate(weights, count);
    }

    /// <summary>
    /// Selected faces end at open edges, so those and their points are on the border and not fully inside. Within the
    /// same domain, the border are the selected elements next to others that aren't.
    /// </summary>
    /// <param name="weights">Of the source domain.</param>
    /// <param name="result">Gets one weight per element of the target domain.</param>
    public void Convert(Geometry geometry, AttributeDomain sourceDomain, float[] weights, AttributeDomain targetDomain, float[] result, Rules rule)
    {
        var count = GeometryElements.GetCount(geometry, targetDomain);
        if (sourceDomain == targetDomain)
        {
            Array.Copy(weights, result, count);
            if (rule != Rules.Border)
                return;

            Grow(geometry, targetDomain, result, count, -1, Connections.Edges);
            for (var element = 0; element < count; element++)
                result[element] = MathF.Min(weights[element], 1 - result[element]);

            return;
        }

        EnsureLength(ref _largest, count);
        EnsureLength(ref _smallest, count);
        Array.Fill(_largest, float.NegativeInfinity, 0, count);
        Array.Fill(_smallest, float.PositiveInfinity, 0, count);
        CollectConnected(geometry, sourceDomain, weights, targetDomain);
        if (sourceDomain is AttributeDomain.Primitive or AttributeDomain.Part)
            CollectOpenEdges(geometry, targetDomain);

        for (var element = 0; element < count; element++)
        {
            // Nothing leads to loose points or empty primitives
            var largest = _largest[element];
            if (float.IsNegativeInfinity(largest))
            {
                result[element] = 0;
                continue;
            }

            result[element] = rule switch
                                  {
                                      Rules.FullyInside => _smallest[element],
                                      Rules.Border      => MathF.Min(largest, 1 - _smallest[element]),
                                      _                 => largest,
                                  };
        }
    }

    private void CollectConnected(Geometry geometry, AttributeDomain sourceDomain, float[] weights, AttributeDomain targetDomain)
    {
        var usesEdges = sourceDomain == AttributeDomain.Edge || targetDomain == AttributeDomain.Edge;
        if (usesEdges && (sourceDomain == AttributeDomain.Point || targetDomain == AttributeDomain.Point))
        {
            var edges = geometry.Edges.Edges;
            for (var edge = 0; edge < edges.Length; edge++)
            {
                if (targetDomain == AttributeDomain.Edge)
                {
                    Collect(edge, weights[edges[edge].PointA]);
                    Collect(edge, weights[edges[edge].PointB]);
                }
                else
                {
                    Collect(edges[edge].PointA, weights[edge]);
                    Collect(edges[edge].PointB, weights[edge]);
                }
            }

            return;
        }

        UpdatePrimitiveParts(geometry);
        var offsets = geometry.PrimitiveVertexOffsets;
        var cornerEdges = usesEdges ? geometry.Edges.CornerEdgeIndices : null;
        for (var primitive = 0; primitive < geometry.PrimitiveCount; primitive++)
        {
            var end = offsets[primitive + 1];
            for (var vertex = offsets[primitive]; vertex < end; vertex++)
            {
                CollectPair(vertex, vertex);

                // An edge also belongs to the corner at its other end
                if (usesEdges && (sourceDomain == AttributeDomain.Vertex || targetDomain == AttributeDomain.Vertex))
                    CollectPair(vertex, vertex + 1 == end ? offsets[primitive] : vertex + 1);
            }

            continue;

            void CollectPair(int edgeVertex, int vertex)
            {
                var source = GetElement(sourceDomain, edgeVertex, vertex);
                var target = GetElement(targetDomain, edgeVertex, vertex);
                if (source >= 0 && target >= 0)
                    Collect(target, weights[source]);
            }

            int GetElement(AttributeDomain domain, int edgeVertex, int vertex)
            {
                return domain switch
                           {
                               AttributeDomain.Point     => geometry.VertexPoints[vertex],
                               AttributeDomain.Vertex    => vertex,
                               AttributeDomain.Primitive => primitive,
                               AttributeDomain.Part      => _primitiveParts[primitive],
                               _                         => cornerEdges![edgeVertex],
                           };
            }
        }
    }

    private void CollectOpenEdges(Geometry geometry, AttributeDomain targetDomain)
    {
        if (targetDomain is not (AttributeDomain.Edge or AttributeDomain.Point or AttributeDomain.Vertex))
            return;

        var edges = geometry.Edges.Edges;
        if (targetDomain == AttributeDomain.Edge)
        {
            for (var edge = 0; edge < edges.Length; edge++)
            {
                if (edges[edge].Face1 < 0)
                    Collect(edge, 0);
            }

            return;
        }

        EnsureLength(ref _isOnOpenEdge, geometry.PointCount);
        Array.Clear(_isOnOpenEdge, 0, geometry.PointCount);
        foreach (var edge in edges)
        {
            if (edge.Face1 >= 0)
                continue;

            _isOnOpenEdge[edge.PointA] = true;
            _isOnOpenEdge[edge.PointB] = true;
        }

        var count = GeometryElements.GetCount(geometry, targetDomain);
        for (var element = 0; element < count; element++)
        {
            if (_isOnOpenEdge[targetDomain == AttributeDomain.Point ? element : geometry.VertexPoints[element]])
                Collect(element, 0);
        }
    }

    private void Collect(int target, float weight)
    {
        Raise(_largest, target, weight);
        _smallest[target] = MathF.Min(_smallest[target], weight);
    }

    private void GrowPoints(Geometry geometry, float[] weights, Connections connection)
    {
        var offsets = geometry.PrimitiveVertexOffsets;
        var vertexPoints = geometry.VertexPoints;
        for (var primitive = 0; primitive < geometry.PrimitiveCount; primitive++)
        {
            var start = offsets[primitive];
            var end = offsets[primitive + 1];
            var isCurve = geometry.PrimitiveKind[primitive] == PrimitiveKinds.Curve;
            if (connection == Connections.Corners && !isCurve)
            {
                var largest = float.NegativeInfinity;
                for (var vertex = start; vertex < end; vertex++)
                    largest = MathF.Max(largest, weights[vertexPoints[vertex]]);

                for (var vertex = start; vertex < end; vertex++)
                    Raise(_grown, vertexPoints[vertex], largest);

                continue;
            }

            var isClosed = !isCurve || geometry.PrimitiveClosed[primitive];
            for (var vertex = start; vertex < end; vertex++)
            {
                if (vertex + 1 == end && !isClosed)
                    break;

                Connect(weights, vertexPoints[vertex], vertexPoints[vertex + 1 == end ? start : vertex + 1]);
            }
        }
    }

    /** Vertices at the same point are neighbors too, so the selection reaches the next face. */
    private void GrowVertices(Geometry geometry, float[] weights, Connections connection)
    {
        var offsets = geometry.PrimitiveVertexOffsets;
        var vertexPoints = geometry.VertexPoints;
        ClearPoints(geometry);
        for (var vertex = 0; vertex < geometry.VertexCount; vertex++)
            Raise(_pointWeights, vertexPoints[vertex], weights[vertex]);

        for (var vertex = 0; vertex < geometry.VertexCount; vertex++)
            Raise(_grown, vertex, _pointWeights[vertexPoints[vertex]]);

        for (var primitive = 0; primitive < geometry.PrimitiveCount; primitive++)
        {
            var start = offsets[primitive];
            var end = offsets[primitive + 1];
            var isCurve = geometry.PrimitiveKind[primitive] == PrimitiveKinds.Curve;
            if (connection == Connections.Corners && !isCurve)
            {
                var largest = float.NegativeInfinity;
                for (var vertex = start; vertex < end; vertex++)
                    largest = MathF.Max(largest, weights[vertex]);

                for (var vertex = start; vertex < end; vertex++)
                    Raise(_grown, vertex, largest);

                continue;
            }

            var isClosed = !isCurve || geometry.PrimitiveClosed[primitive];
            for (var vertex = start; vertex < end; vertex++)
            {
                if (vertex + 1 == end && !isClosed)
                    break;

                Connect(weights, vertex, vertex + 1 == end ? start : vertex + 1);
            }
        }
    }

    private void GrowPrimitives(Geometry geometry, float[] weights, Connections connection)
    {
        var offsets = geometry.PrimitiveVertexOffsets;
        var isAcrossCorners = connection == Connections.Corners;
        var links = isAcrossCorners ? geometry.VertexPoints : geometry.Edges.CornerEdgeIndices;
        var linkCount = isAcrossCorners ? geometry.PointCount : geometry.Edges.Edges.Length;
        EnsureLength(ref _pointWeights, linkCount);
        Array.Fill(_pointWeights, float.NegativeInfinity, 0, linkCount);
        for (var primitive = 0; primitive < geometry.PrimitiveCount; primitive++)
        {
            for (var vertex = offsets[primitive]; vertex < offsets[primitive + 1]; vertex++)
            {
                if (links[vertex] >= 0)
                    Raise(_pointWeights, links[vertex], weights[primitive]);
            }
        }

        for (var primitive = 0; primitive < geometry.PrimitiveCount; primitive++)
        {
            for (var vertex = offsets[primitive]; vertex < offsets[primitive + 1]; vertex++)
            {
                if (links[vertex] >= 0)
                    Raise(_grown, primitive, _pointWeights[links[vertex]]);
            }
        }
    }

    /** Edges are neighbors if they meet at a point, and across corners also if they belong to the same face. */
    private void GrowEdges(Geometry geometry, float[] weights, Connections connection)
    {
        var edges = geometry.Edges.Edges;
        ClearPoints(geometry);
        for (var edge = 0; edge < edges.Length; edge++)
        {
            Raise(_pointWeights, edges[edge].PointA, weights[edge]);
            Raise(_pointWeights, edges[edge].PointB, weights[edge]);
        }

        for (var edge = 0; edge < edges.Length; edge++)
        {
            Raise(_grown, edge, _pointWeights[edges[edge].PointA]);
            Raise(_grown, edge, _pointWeights[edges[edge].PointB]);
        }

        if (connection != Connections.Corners)
            return;

        var offsets = geometry.PrimitiveVertexOffsets;
        var cornerEdges = geometry.Edges.CornerEdgeIndices;
        for (var primitive = 0; primitive < geometry.PrimitiveCount; primitive++)
        {
            if (geometry.PrimitiveKind[primitive] == PrimitiveKinds.Curve)
                continue;

            var largest = float.NegativeInfinity;
            for (var vertex = offsets[primitive]; vertex < offsets[primitive + 1]; vertex++)
                largest = MathF.Max(largest, weights[cornerEdges[vertex]]);

            for (var vertex = offsets[primitive]; vertex < offsets[primitive + 1]; vertex++)
                Raise(_grown, cornerEdges[vertex], largest);
        }
    }

    private void Connect(float[] weights, int a, int b)
    {
        Raise(_grown, a, weights[b]);
        Raise(_grown, b, weights[a]);
    }

    private void ClearPoints(Geometry geometry)
    {
        EnsureLength(ref _pointWeights, geometry.PointCount);
        Array.Fill(_pointWeights, float.NegativeInfinity, 0, geometry.PointCount);
    }

    private void UpdatePrimitiveParts(Geometry geometry)
    {
        EnsureLength(ref _primitiveParts, geometry.PrimitiveCount);
        Array.Fill(_primitiveParts, -1, 0, geometry.PrimitiveCount);
        for (var part = 0; part < geometry.Parts.Length; part++)
        {
            var range = geometry.Parts[part];
            for (var primitive = range.PrimitiveStart; primitive < Math.Min(range.PrimitiveStart + range.PrimitiveCount, geometry.PrimitiveCount); primitive++)
                _primitiveParts[primitive] = part;
        }
    }

    private static void Raise(float[] weights, int element, float weight)
    {
        if (weight > weights[element])
            weights[element] = weight;
    }

    private static void Negate(float[] weights, int count)
    {
        for (var element = 0; element < count; element++)
            weights[element] = -weights[element];
    }

    private static void EnsureLength<T>(ref T[] array, int length)
    {
        if (array.Length < length)
            array = new T[length];
    }

    /** The same order in which ops look for the weights of points. */
    private static readonly AttributeDomain[] _lookupOrder =
        [AttributeDomain.Point, AttributeDomain.Vertex, AttributeDomain.Primitive, AttributeDomain.Part, AttributeDomain.Edge];

    private float[] _grown = [];
    private float[] _largest = [];
    private float[] _smallest = [];

    /** Per point, or per edge where faces are connected by edges. */
    private float[] _pointWeights = [];
    private int[] _primitiveParts = [];
    private bool[] _isOnOpenEdge = [];
}
