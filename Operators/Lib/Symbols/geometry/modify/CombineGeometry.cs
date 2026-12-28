#nullable enable
using System.Runtime.InteropServices;
using Lib.Utils;

namespace Lib.geometry.modify;

/// <summary>
/// Appends any number of geometries into one, keeping their points, primitives and point, vertex, primitive and part
/// attributes. Each input keeps its parts; an input without parts becomes one part. Inputs without an attribute get a
/// neutral value: white, no material, scale 1, their face normals or point orientations, otherwise zero. Edge attributes are dropped, since
/// edges are rebuilt from the combined topology.
/// </summary>
[Guid("1e43e19f-8fcd-40e7-8e02-928dd1d0df73")]
internal sealed class CombineGeometry : Instance<CombineGeometry>
{
    [Output(Guid = "b8b6b0ff-7d5c-4daa-ba8e-8642e000b882")]
    public readonly Slot<Geometry?> Result = new();

    public CombineGeometry()
    {
        Result.UpdateAction = Update;
    }

    private void Update(EvaluationContext context)
    {
        _sources.Clear();
        var inputs = Geometries.GetCollectedTypedInputs();
        for (var index = 0; index < inputs.Count; index++)
        {
            var geometry = inputs[index].GetValue(context);
            if (geometry != null && geometry.PointCount > 0)
                _sources.Add(geometry);
        }

        Geometries.DirtyFlag.Clear();

        if (_sources.Count == 0)
        {
            Result.Value = null;
            return;
        }

        // Geometry is immutable in the graph, so a single input can pass through unchanged.
        if (_sources.Count == 1)
        {
            Result.Value = _sources[0];
            return;
        }

        CombineTopology();
        CombineParts();
        CombineAttributes();
        if (HasStaleAttributes())
        {
            _output.Attributes.Clear();
            CombineAttributes();
        }

        _output.InvalidateTopologyCaches();
        Result.Value = _output;
    }

    private void CombineTopology()
    {
        int pointCount = 0, primitiveCount = 0, vertexCount = 0;
        foreach (var source in _sources)
        {
            pointCount += source.PointCount;
            primitiveCount += source.PrimitiveCount;
            vertexCount += source.VertexCount;
        }

        _output.Resize(pointCount, primitiveCount, vertexCount);

        int pointStart = 0, primitiveStart = 0, vertexStart = 0;
        foreach (var source in _sources)
        {
            Array.Copy(source.Positions, 0, _output.Positions, pointStart, source.PointCount);
            Array.Copy(source.PrimitiveKind, 0, _output.PrimitiveKind, primitiveStart, source.PrimitiveCount);
            Array.Copy(source.PrimitiveClosed, 0, _output.PrimitiveClosed, primitiveStart, source.PrimitiveCount);
            for (var primitive = 0; primitive < source.PrimitiveCount; primitive++)
                _output.PrimitiveVertexOffsets[primitiveStart + primitive] = source.PrimitiveVertexOffsets[primitive] + vertexStart;

            for (var vertex = 0; vertex < source.VertexCount; vertex++)
                _output.VertexPoints[vertexStart + vertex] = source.VertexPoints[vertex] + pointStart;

            pointStart += source.PointCount;
            primitiveStart += source.PrimitiveCount;
            vertexStart += source.VertexCount;
        }

        _output.PrimitiveVertexOffsets[primitiveCount] = vertexCount;
    }

    /// <summary>
    /// Ids and seed indices are renumbered in output order, because each input counts its parts from zero and
    /// per-part variations would otherwise repeat.
    /// </summary>
    private void CombineParts()
    {
        var partCount = 0;
        foreach (var source in _sources)
            partCount += GetPartCount(source);

        if (_output.Parts.Length != partCount)
            _output.Parts = new PrimitivePart[partCount];

        var partIndex = 0;
        var primitiveStart = 0;
        foreach (var source in _sources)
        {
            if (source.Parts.Length > 0)
            {
                foreach (var part in source.Parts)
                {
                    _output.Parts[partIndex] = new PrimitivePart(part.PrimitiveStart + primitiveStart, part.PrimitiveCount, part.Pivot, partIndex, partIndex);
                    partIndex++;
                }
            }
            else if (source.PrimitiveCount > 0)
            {
                _output.Parts[partIndex] = new PrimitivePart(primitiveStart, source.PrimitiveCount, GetBoundsCenter(source), partIndex, partIndex);
                partIndex++;
            }

            primitiveStart += source.PrimitiveCount;
        }
    }

    private void CombineAttributes()
    {
        _convertedCount = 0;
        AddVertexColorsForMixedDomains();
        for (var sourceIndex = 0; sourceIndex < _sources.Count; sourceIndex++)
        {
            var attributes = _sources[sourceIndex].Attributes;
            for (var attributeIndex = 0; attributeIndex < attributes.Count; attributeIndex++)
            {
                var attribute = attributes[attributeIndex];
                if (attribute.Domain is not (AttributeDomain.Point or AttributeDomain.Vertex or AttributeDomain.Primitive or AttributeDomain.Part))
                    continue;

                if (IsDefinedByEarlierSource(sourceIndex, attribute))
                    continue;

                switch (attribute)
                {
                    case GeometryAttribute<float> floats:
                        CombineAttribute(floats);
                        break;
                    case GeometryAttribute<int> ints:
                        CombineAttribute(ints);
                        break;
                    case GeometryAttribute<Vector2> vectors2:
                        CombineAttribute(vectors2);
                        break;
                    case GeometryAttribute<Vector3> vectors3:
                        CombineAttribute(vectors3);
                        break;
                    case GeometryAttribute<Vector4> vectors4:
                        CombineAttribute(vectors4);
                        break;
                }
            }
        }
    }

    /** The first input that has an attribute decides its type; same-named attributes of another type stay zero. */
    private bool IsDefinedByEarlierSource(int sourceIndex, GeometryAttribute attribute)
    {
        for (var earlier = 0; earlier < sourceIndex; earlier++)
        {
            if (FindAttribute(_sources[earlier].Attributes, attribute.Name, attribute.Domain) != null)
                return true;
        }

        return false;
    }

    private void CombineAttribute<T>(GeometryAttribute<T> first) where T : unmanaged
    {
        CombineAttribute(first, first.Domain);
    }

    private void CombineAttribute<T>(GeometryAttribute<T> first, AttributeDomain domain) where T : unmanaged
    {
        var target = _output.Attributes.GetOrCreate<T>(first.Name, domain, GetElementCount(_output, domain), first.TypeInfo).Values;
        Array.Clear(target);
        var start = 0;
        foreach (var source in _sources)
        {
            var count = GetElementCount(source, domain);
            var range = target.AsSpan(start, count);
            if (GeometryAttributeConverter.Find(source.Attributes, first.Name, domain) is GeometryAttribute<T> values)
            {
                var converted = (GeometryAttribute<T>)Convert(source, values, domain);
                converted.Values.AsSpan(0, Math.Min(count, converted.Values.Length)).CopyTo(range);
            }
            else
            {
                FillMissing(source, first, domain, range);
            }

            start += count;
        }
    }

    /// <summary>
    /// Drawing uses the colors of one domain only. Converting face colors to points would blur them, so inputs with
    /// colors on different domains also get vertex colors, which can hold both.
    /// </summary>
    private void AddVertexColorsForMixedDomains()
    {
        GeometryAttribute<Vector4>? first = null;
        _hasMixedColorDomains = false;
        foreach (var source in _sources)
        {
            if (GeometryAttributeConverter.Find(source.Attributes, GeometryAttributeNames.Color, AttributeDomain.Vertex) is not GeometryAttribute<Vector4> colors)
                continue;

            first ??= colors;
            _hasMixedColorDomains |= colors.Domain != first.Domain;
        }

        if (first != null && _hasMixedColorDomains)
            CombineAttribute(first, AttributeDomain.Vertex);
    }

    private GeometryAttribute Convert(Geometry source, GeometryAttribute attribute, AttributeDomain domain)
    {
        if (attribute.Domain == domain)
            return attribute;

        // Each conversion keeps its own buffer, so animated inputs don't allocate
        if (_convertedCount == _converted.Count)
            _converted.Add(null);

        var buffer = _converted[_convertedCount];
        var hasImplicitPart = domain == AttributeDomain.Part && source.Parts.Length == 0;
        var result = _converter.Convert(hasImplicitPart ? GetAsSinglePart(source) : source, attribute, domain, ref buffer);
        _converted[_convertedCount++] = buffer;
        return result;
    }

    /** The part an input without parts gets in the output. */
    private Geometry GetAsSinglePart(Geometry source)
    {
        _singlePart.Positions = source.Positions;
        _singlePart.PrimitiveVertexOffsets = source.PrimitiveVertexOffsets;
        _singlePart.VertexPoints = source.VertexPoints;
        _singlePart.PrimitiveKind = source.PrimitiveKind;
        _singlePart.PrimitiveClosed = source.PrimitiveClosed;
        if (_singlePart.Parts.Length != 1)
            _singlePart.Parts = new PrimitivePart[1];

        _singlePart.Parts[0] = new PrimitivePart(0, source.PrimitiveCount, Vector3.Zero, 0, 0);
        _singlePart.InvalidateTopologyCaches();
        return _singlePart;
    }

    /** Where zero isn't neutral: it would draw an input black, unlit or with no size, or give its points an invalid rotation. */
    private void FillMissing<T>(Geometry source, GeometryAttribute<T> attribute, AttributeDomain domain, Span<T> target) where T : unmanaged
    {
        if (typeof(T) == typeof(Vector4))
        {
            var values = MemoryMarshal.Cast<T, Vector4>(target);
            if (Matches(attribute, GeometryAttributeNames.Color))
            {
                values.Fill(Vector4.One);
            }
            else if (domain == AttributeDomain.Point && Matches(attribute, GeometryAttributeNames.Orientation))
            {
                _orientations.Compute(source);
                MemoryMarshal.Cast<Quaternion, Vector4>(_orientations.Rotations.AsSpan(0, source.PointCount)).CopyTo(values);
            }
            else if (attribute.TypeInfo == AttributeTypeInfos.Quaternion)
            {
                values.Fill(Vector4.UnitW);
            }
        }
        else if (typeof(T) == typeof(Vector3) && domain == AttributeDomain.Vertex && Matches(attribute, GeometryAttributeNames.Normal))
        {
            FillFaceNormals(source, MemoryMarshal.Cast<T, Vector3>(target));
        }
        else if (typeof(T) == typeof(int))
        {
            MemoryMarshal.Cast<T, int>(target).Fill(GeometryAttributeNames.GetMissingInt(attribute.Name));
        }
        else if (domain == AttributeDomain.Point && Matches(attribute, GeometryAttributeNames.Scale))
        {
            if (typeof(T) == typeof(Vector3))
                MemoryMarshal.Cast<T, Vector3>(target).Fill(Vector3.One);
            else if (typeof(T) == typeof(float))
                MemoryMarshal.Cast<T, float>(target).Fill(1);
        }
    }

    private static void FillFaceNormals(Geometry source, Span<Vector3> normals)
    {
        for (var primitive = 0; primitive < source.PrimitiveCount; primitive++)
        {
            var start = source.PrimitiveVertexOffsets[primitive];
            var end = source.PrimitiveVertexOffsets[primitive + 1];
            var normal = PolygonTriangulator.GetFaceNormal(source.Positions, source.VertexPoints, start, end);
            normals[start..end].Fill(normal.LengthSquared() > 1e-20f ? Vector3.Normalize(normal) : Vector3.UnitY);
        }
    }

    private static bool Matches(GeometryAttribute attribute, string name)
    {
        return string.Equals(attribute.Name, name, StringComparison.OrdinalIgnoreCase);
    }

    /** True when the output still holds an attribute from an earlier update that no input provides any more. */
    private bool HasStaleAttributes()
    {
        var attributes = _output.Attributes;
        for (var index = 0; index < attributes.Count; index++)
        {
            var attribute = attributes[index];
            var isProvided = _hasMixedColorDomains && attribute.Domain == AttributeDomain.Vertex && Matches(attribute, GeometryAttributeNames.Color);
            foreach (var source in _sources)
            {
                var match = FindAttribute(source.Attributes, attribute.Name, attribute.Domain);
                if (match == null)
                    continue;

                isProvided = match.ValueType == attribute.ValueType;
                break;
            }

            if (!isProvided)
                return true;
        }

        return false;
    }

    private static GeometryAttribute? FindAttribute(GeometryAttributes attributes, string name, AttributeDomain domain)
    {
        for (var index = 0; index < attributes.Count; index++)
        {
            var attribute = attributes[index];
            if (attribute.Domain == domain && string.Equals(attribute.Name, name, StringComparison.OrdinalIgnoreCase))
                return attribute;
        }

        return null;
    }

    private static int GetElementCount(Geometry geometry, AttributeDomain domain)
    {
        return domain switch
                   {
                       AttributeDomain.Point     => geometry.PointCount,
                       AttributeDomain.Vertex    => geometry.VertexCount,
                       AttributeDomain.Primitive => geometry.PrimitiveCount,
                       AttributeDomain.Part      => GetPartCount(geometry),
                       _                         => 0,
                   };
    }

    private static int GetPartCount(Geometry geometry)
    {
        return geometry.Parts.Length > 0 ? geometry.Parts.Length : geometry.PrimitiveCount > 0 ? 1 : 0;
    }

    private static Vector3 GetBoundsCenter(Geometry geometry)
    {
        var min = new Vector3(float.MaxValue);
        var max = new Vector3(float.MinValue);
        foreach (var position in geometry.Positions)
        {
            min = Vector3.Min(min, position);
            max = Vector3.Max(max, position);
        }

        return (min + max) * 0.5f;
    }

    private readonly Geometry _output = new();
    private readonly List<Geometry> _sources = [];
    private readonly Geometry _singlePart = new();
    private readonly GeometryAttributeConverter _converter = new();
    private readonly GeometryPointOrientations _orientations = new();
    private readonly List<GeometryAttribute?> _converted = [];
    private int _convertedCount;
    private bool _hasMixedColorDomains;

    [Input(Guid = "c0340fa2-bf70-4cd2-9779-32db528c6ef3")]
    public readonly MultiInputSlot<Geometry> Geometries = new();
}
