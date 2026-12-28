#nullable enable
using System;
using T3.Core.DataTypes;

namespace Lib.Utils;

/// <summary>
/// Reverses the vertex order of polygons, which turns them around: a mirroring transform would otherwise leave them
/// inside out. Vertex and edge attributes keep their place; values such as normals are not changed. Reuse one per op.
/// </summary>
internal sealed class GeometryPolygonFlip
{
    /// <param name="geometry">An op's own output. Its arrays may be shared with the input: they are replaced, not written to.</param>
    /// <param name="flippedPrimitives">Which polygons to flip, at least PrimitiveCount long. Null flips all. Curves never are.</param>
    public void Apply(Geometry geometry, bool[]? flippedPrimitives = null)
    {
        if (_vertexPoints.Length != geometry.VertexCount)
            _vertexPoints = new int[geometry.VertexCount];

        var offsets = geometry.PrimitiveVertexOffsets;
        _vertexSources.Clear();
        for (var primitive = 0; primitive < geometry.PrimitiveCount; primitive++)
        {
            var start = offsets[primitive];
            var end = offsets[primitive + 1];
            var isFlipped = geometry.PrimitiveKind[primitive] == PrimitiveKinds.Polygon && flippedPrimitives?[primitive] != false;
            for (var vertex = start; vertex < end; vertex++)
            {
                // The first vertex stays the first
                var source = isFlipped && vertex > start ? start + end - vertex : vertex;
                _vertexSources.AddCopy(source);
                _vertexPoints[vertex] = geometry.VertexPoints[source];
            }
        }

        // The original order is needed until the edge attributes are matched
        _source.Positions = geometry.Positions;
        _source.PrimitiveVertexOffsets = offsets;
        _source.VertexPoints = geometry.VertexPoints;
        _source.PrimitiveKind = geometry.PrimitiveKind;
        _source.PrimitiveClosed = geometry.PrimitiveClosed;
        _source.InvalidateTopologyCaches();
        _source.Attributes.Clear();
        for (var index = geometry.Attributes.Count - 1; index >= 0; index--)
        {
            var attribute = geometry.Attributes[index];
            if (attribute.Domain is not (AttributeDomain.Vertex or AttributeDomain.Edge))
                continue;

            _source.Attributes.Add(attribute);
            geometry.Attributes.Remove(attribute.Name, attribute.Domain);
        }

        geometry.VertexPoints = _vertexPoints;
        geometry.InvalidateTopologyCaches();
        _vertexSources.Apply(_source.Attributes, geometry.Attributes, AttributeDomain.Vertex);
        _edges.Carry(_source, geometry);
        _source.Attributes.Clear();
    }

    private readonly Geometry _source = new();
    private readonly GeometryAttributeBlend _vertexSources = new();
    private readonly GeometryEdgeCarrier _edges = new();
    private int[] _vertexPoints = [];
}
