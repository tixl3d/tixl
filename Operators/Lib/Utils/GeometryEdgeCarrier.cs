#nullable enable
using System;
using System.Collections.Generic;
using T3.Core.DataTypes;

namespace Lib.Utils;

/// <summary>
/// Carries edge attributes to a geometry with other polygons. Edges are numbered by the polygons that use them, so they
/// are matched by the points at their ends.
/// </summary>
internal sealed class GeometryEdgeCarrier
{
    /// <param name="pointSources">Per target point its source point, or ~point for a mirrored copy. Null if both have the same points.</param>
    public void Carry(Geometry source, Geometry target, List<int>? pointSources = null)
    {
        if (!HasEdgeAttributes(source.Attributes))
            return;

        _sourceEdges.Clear();
        var sourceEdges = source.Edges.Edges;
        for (var index = 0; index < sourceEdges.Length; index++)
            _sourceEdges[GetKey(sourceEdges[index].PointA, sourceEdges[index].PointB)] = index;

        _stencil.Clear();
        foreach (var edge in target.Edges.Edges)
        {
            _stencil.Begin();
            if (_sourceEdges.TryGetValue(GetKey(GetSource(pointSources, edge.PointA), GetSource(pointSources, edge.PointB)), out var sourceEdge))
                _stencil.Push(sourceEdge, 1);
        }

        _stencil.Apply(source.Attributes, target.Attributes, AttributeDomain.Edge);
    }

    private static bool HasEdgeAttributes(GeometryAttributes attributes)
    {
        for (var index = 0; index < attributes.Count; index++)
        {
            if (attributes[index].Domain == AttributeDomain.Edge)
                return true;
        }

        return false;
    }

    private static int GetSource(List<int>? pointSources, int point)
    {
        if (pointSources == null)
            return point;

        var source = pointSources[point];
        return source >= 0 ? source : ~source;
    }

    private static (int, int) GetKey(int a, int b) => a < b ? (a, b) : (b, a);

    private readonly Dictionary<(int, int), int> _sourceEdges = [];
    private readonly GeometryAttributeStencil _stencil = new();
}
