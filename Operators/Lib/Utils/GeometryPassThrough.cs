#nullable enable
using System;
using System.Collections.Generic;
using System.Numerics;
using T3.Core.DataTypes;

namespace Lib.Utils;

/// <summary>
/// Adds the primitives an op didn't use to its result, so a geometry that mixes curves and polygons keeps both. They
/// are added to the end of the part they came from, together with their points and all attributes. In contrast to
/// <see cref="GeometryCurvePassThrough"/> this needs an op that builds its parts in the order of the source parts, and
/// it reuses its output. Reuse one per op.
/// </summary>
internal sealed class GeometryPassThrough
{
    /// <summary>For ops that work on polygons: adds all curves.</summary>
    /// <param name="partSources">Per part of the result: its index in the source, ascending; 0 if the source has no parts.</param>
    public Geometry AddCurves(Geometry result, Geometry source, List<int> partSources)
    {
        EnsureLength(ref _isAdded, source.PrimitiveCount);
        for (var primitive = 0; primitive < source.PrimitiveCount; primitive++)
            _isAdded[primitive] = source.PrimitiveKind[primitive] == PrimitiveKinds.Curve;

        return Combine(result, source, partSources);
    }

    /// <summary>For ops that work on closed curves: adds everything else, and with keepCurves also the used curves.</summary>
    /// <param name="partSources">Per part of the result: its index in the source, ascending; 0 if the source has no parts.</param>
    /// <param name="selection">Selection of primitives: unselected curves were not used.</param>
    public Geometry AddAllButClosedCurves(Geometry result, Geometry source, List<int> partSources, bool keepCurves, GeometrySelection? selection = null)
    {
        EnsureLength(ref _isAdded, source.PrimitiveCount);
        for (var primitive = 0; primitive < source.PrimitiveCount; primitive++)
        {
            var isUsed = source.PrimitiveKind[primitive] == PrimitiveKinds.Curve
                         && source.PrimitiveClosed[primitive]
                         && (selection == null || selection.IsSelected(primitive));
            _isAdded[primitive] = keepCurves || !isUsed;
        }

        return Combine(result, source, partSources);
    }

    private Geometry Combine(Geometry result, Geometry source, List<int> partSources)
    {
        if (Array.IndexOf(_isAdded, true, 0, source.PrimitiveCount) < 0)
            return result;

        CollectPrimitives(result, source, partSources);
        CollectPoints(result, source);

        _output.Resize(_points.Count, _primitives.Count, _vertices.Count);
        for (var index = 0; index < _points.Count; index++)
            _output.Positions[index] = _points[index] >= 0 ? result.Positions[_points[index]] : source.Positions[~_points[index]];

        for (var index = 0; index < _vertices.Count; index++)
        {
            _output.VertexPoints[index] = _vertices[index] >= 0
                                              ? result.VertexPoints[_vertices[index]]
                                              : _addedPoints[source.VertexPoints[~_vertices[index]]];
        }

        for (var index = 0; index < _primitives.Count; index++)
        {
            var geometry = _primitives[index] >= 0 ? result : source;
            var primitive = _primitives[index] >= 0 ? _primitives[index] : ~_primitives[index];
            _output.PrimitiveVertexOffsets[index] = _offsets[index];
            _output.PrimitiveKind[index] = geometry.PrimitiveKind[primitive];
            _output.PrimitiveClosed[index] = geometry.PrimitiveClosed[primitive];
        }

        _output.PrimitiveVertexOffsets[_primitives.Count] = _vertices.Count;
        _output.Parts = _parts.ToArray();
        _output.Attributes.Clear();
        CombineAttributes(result, source, AttributeDomain.Point, _points);
        CombineAttributes(result, source, AttributeDomain.Vertex, _vertices);
        CombineAttributes(result, source, AttributeDomain.Primitive, _primitives);
        if (_partIndices.Count > 0)
            CombineAttributes(result, source, AttributeDomain.Part, _partIndices);

        _output.InvalidateTopologyCaches();
        CombineEdgeAttributes(result, source);
        return _output;
    }

    /// <summary>Order of the primitives: per part those of the result, then the added ones.</summary>
    private void CollectPrimitives(Geometry result, Geometry source, List<int> partSources)
    {
        _primitives.Clear();
        _vertices.Clear();
        _offsets.Clear();
        _parts.Clear();
        _partIndices.Clear();

        var hasParts = source.Parts.Length > 0;
        var partCount = hasParts ? source.Parts.Length : 1;
        var resultPart = 0;
        for (var partIndex = 0; partIndex < partCount; partIndex++)
        {
            var part = hasParts ? source.Parts[partIndex] : new PrimitivePart(0, source.PrimitiveCount, Vector3.Zero, 0, 0);
            var start = _primitives.Count;
            var isInResult = resultPart < partSources.Count && partSources[resultPart] == partIndex;
            if (isInResult)
            {
                var range = result.Parts[resultPart++];
                for (var primitive = range.PrimitiveStart; primitive < range.PrimitiveStart + range.PrimitiveCount; primitive++)
                    AddPrimitive(result, primitive, isAdded: false);
            }

            for (var primitive = part.PrimitiveStart; primitive < part.PrimitiveStart + part.PrimitiveCount; primitive++)
            {
                if (!_isAdded[primitive])
                    continue;

                AddPrimitive(source, primitive, isAdded: true);
                _isAdded[primitive] = false;
            }

            var count = _primitives.Count - start;
            if (count == 0 || (!hasParts && !isInResult))
                continue;

            _parts.Add(new PrimitivePart(start, count, part.Pivot, part.Id, part.SeedIndex));
            if (hasParts)
                _partIndices.Add(~partIndex);
        }

        // Primitives that belong to no part stay without one
        for (var primitive = 0; primitive < source.PrimitiveCount; primitive++)
        {
            if (_isAdded[primitive])
                AddPrimitive(source, primitive, isAdded: true);
        }
    }

    private void AddPrimitive(Geometry geometry, int primitive, bool isAdded)
    {
        _primitives.Add(isAdded ? ~primitive : primitive);
        _offsets.Add(_vertices.Count);
        for (var vertex = geometry.PrimitiveVertexOffsets[primitive]; vertex < geometry.PrimitiveVertexOffsets[primitive + 1]; vertex++)
            _vertices.Add(isAdded ? ~vertex : vertex);
    }

    /// <summary>All points of the result, then the source points that the added primitives use.</summary>
    private void CollectPoints(Geometry result, Geometry source)
    {
        _points.Clear();
        for (var point = 0; point < result.PointCount; point++)
            _points.Add(point);

        EnsureLength(ref _addedPoints, source.PointCount);
        Array.Fill(_addedPoints, -1, 0, source.PointCount);
        foreach (var vertex in _vertices)
        {
            if (vertex >= 0)
                continue;

            var point = source.VertexPoints[~vertex];
            if (_addedPoints[point] >= 0)
                continue;

            _addedPoints[point] = _points.Count;
            _points.Add(~point);
        }
    }

    /// <summary>Attributes that only one side has are zero on the other, and a MaterialIndex is -1.</summary>
    private void CombineAttributes(Geometry result, Geometry source, AttributeDomain domain, List<int> indices)
    {
        for (var index = 0; index < result.Attributes.Count; index++)
        {
            var attribute = result.Attributes[index];
            if (attribute.Domain == domain)
                Combine(attribute, attribute, Find(source.Attributes, attribute), indices);
        }

        for (var index = 0; index < source.Attributes.Count; index++)
        {
            var attribute = source.Attributes[index];
            if (attribute.Domain == domain && Find(result.Attributes, attribute) == null && !GeometryFaceMarks.IsReplaced(result.Attributes, attribute))
                Combine(attribute, null, attribute, indices);
        }
    }

    private void Combine(GeometryAttribute type, GeometryAttribute? result, GeometryAttribute? source, List<int> indices)
    {
        switch (type)
        {
            case GeometryAttribute<float>:
                Fill<float>(type, result, source, indices);
                break;
            case GeometryAttribute<int>:
                Fill<int>(type, result, source, indices);
                break;
            case GeometryAttribute<Vector2>:
                Fill<Vector2>(type, result, source, indices);
                break;
            case GeometryAttribute<Vector3>:
                Fill<Vector3>(type, result, source, indices);
                break;
            case GeometryAttribute<Vector4>:
                Fill<Vector4>(type, result, source, indices);
                break;
        }
    }

    private void Fill<T>(GeometryAttribute type, GeometryAttribute? result, GeometryAttribute? source, List<int> indices) where T : unmanaged
    {
        var values = _output.Attributes.GetOrCreate<T>(type.Name, type.Domain, indices.Count, type.TypeInfo).Values;
        var resultValues = (result as GeometryAttribute<T>)?.Values;
        var sourceValues = (source as GeometryAttribute<T>)?.Values;
        var missing = typeof(T) == typeof(int) ? (T)(object)GeometryAttributeNames.GetMissingInt(type.Name) : default;
        for (var index = 0; index < indices.Count; index++)
        {
            var from = indices[index];
            var fromValues = from >= 0 ? resultValues : sourceValues;
            values[index] = fromValues == null ? missing : fromValues[from >= 0 ? from : ~from];
        }
    }

    /// <summary>Edges are numbered by the polygons that use them, so their attributes are matched by their points.</summary>
    private void CombineEdgeAttributes(Geometry result, Geometry source)
    {
        if (!HasEdgeAttributes(result) && !HasEdgeAttributes(source))
            return;

        _edgeSources.Clear();
        var resultEdges = result.Edges.Edges;
        for (var index = 0; index < resultEdges.Length; index++)
            _edgeSources[GetKey(resultEdges[index].PointA, resultEdges[index].PointB)] = index;

        var sourceEdges = source.Edges.Edges;
        for (var index = 0; index < sourceEdges.Length; index++)
        {
            var a = _addedPoints[sourceEdges[index].PointA];
            var b = _addedPoints[sourceEdges[index].PointB];
            if (a >= 0 && b >= 0)
                _edgeSources[GetKey(a, b)] = ~index;
        }

        _edges.Clear();
        foreach (var edge in _output.Edges.Edges)
            _edges.Add(_edgeSources[GetKey(edge.PointA, edge.PointB)]);

        CombineAttributes(result, source, AttributeDomain.Edge, _edges);
    }

    private static (int, int) GetKey(int a, int b) => a < b ? (a, b) : (b, a);

    private static bool HasEdgeAttributes(Geometry geometry)
    {
        for (var index = 0; index < geometry.Attributes.Count; index++)
        {
            if (geometry.Attributes[index].Domain == AttributeDomain.Edge)
                return true;
        }

        return false;
    }

    private static GeometryAttribute? Find(GeometryAttributes attributes, GeometryAttribute match)
    {
        for (var index = 0; index < attributes.Count; index++)
        {
            var attribute = attributes[index];
            if (attribute.Domain == match.Domain && string.Equals(attribute.Name, match.Name, StringComparison.OrdinalIgnoreCase))
                return attribute;
        }

        return null;
    }

    private static void EnsureLength<T>(ref T[] array, int length)
    {
        if (array.Length < length)
            array = new T[length];
    }

    /** Per source primitive: whether it is still to be added. */
    private bool[] _isAdded = [];

    /** Per source point: its index in the output, or -1. */
    private int[] _addedPoints = [];

    /** Per output element: its index in the result, or the complement of its index in the source. */
    private readonly List<int> _points = [];
    private readonly List<int> _vertices = [];
    private readonly List<int> _primitives = [];
    private readonly List<int> _partIndices = [];
    private readonly List<int> _edges = [];

    private readonly List<int> _offsets = [];
    private readonly List<PrimitivePart> _parts = [];
    private readonly Dictionary<(int, int), int> _edgeSources = [];
    private readonly Geometry _output = new();
}
