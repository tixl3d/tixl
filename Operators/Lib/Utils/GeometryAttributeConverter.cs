#nullable enable
using System;
using System.Numerics;
using T3.Core.DataTypes;

namespace Lib.Utils;

/// <summary>
/// Finds an attribute by name on any domain and converts it to the domain an op works on. The vertices link every
/// point, primitive and part, so each element combines the values reached through its vertices: a primitive those of its
/// points, a point those of the primitives around it. Edge attributes have no such link and are never converted.
/// </summary>
internal sealed class GeometryAttributeConverter
{
    public enum Reductions
    {
        /** Ints take the first value instead, since they are often ids; orientations are re-normalized. */
        Average,

        /** For float and int attributes that decide on elements: the largest value counts. */
        Largest,

        /** Like Largest, by absolute value. */
        LargestMagnitude,
    }

    /// <summary>The attribute on <paramref name="domain"/>, otherwise on points, vertices, primitives or parts, in this order.</summary>
    public static GeometryAttribute? Find(GeometryAttributes attributes, string name, AttributeDomain domain)
    {
        var attribute = FindOnDomain(attributes, name, domain);
        for (var index = 0; attribute == null && index < _lookupOrder.Length; index++)
        {
            if (_lookupOrder[index] != domain)
                attribute = FindOnDomain(attributes, name, _lookupOrder[index]);
        }

        return attribute;
    }

    /// <summary>
    /// The attribute itself when it is on <paramref name="targetDomain"/>, otherwise a converted copy. Elements no
    /// vertex reaches (loose points, empty parts) get zero.
    /// </summary>
    /// <param name="buffer">Owned by the caller and reused, so repeated conversions don't allocate.</param>
    public GeometryAttribute Convert(Geometry geometry, GeometryAttribute attribute, AttributeDomain targetDomain,
                                     ref GeometryAttribute? buffer, Reductions reduction = Reductions.Average)
    {
        if (attribute.Domain == targetDomain)
            return attribute;

        var count = GeometryElements.GetCount(geometry, targetDomain);
        if (buffer == null || buffer.Domain != targetDomain || buffer.ValueType != attribute.ValueType
            || buffer.TypeInfo != attribute.TypeInfo || !string.Equals(buffer.Name, attribute.Name, StringComparison.Ordinal))
        {
            buffer = Create(attribute, targetDomain, count);
        }

        buffer.Resize(count);
        if (_sums.Length < count)
        {
            _sums = new Vector4[count];
            _counts = new int[count];
        }

        Array.Clear(_sums, 0, count);
        Array.Clear(_counts, 0, count);
        UpdateVertexOwners(geometry);

        var isAverage = reduction == Reductions.Average;
        var takesFirst = isAverage && attribute is GeometryAttribute<int>;
        var isOrientation = attribute.TypeInfo == AttributeTypeInfos.Quaternion;
        for (var vertex = 0; vertex < geometry.VertexCount; vertex++)
        {
            var target = GetElement(geometry, targetDomain, vertex);
            var source = GetElement(geometry, attribute.Domain, vertex);
            if (target < 0 || source < 0 || source >= attribute.Count || (takesFirst && _counts[target] > 0))
                continue;

            var value = Read(attribute, source);
            if (!isAverage)
            {
                if (_counts[target] == 0 || IsLarger(value.X, _sums[target].X, reduction))
                    _sums[target] = value;

                _counts[target] = 1;
                continue;
            }

            if (isOrientation && _counts[target] > 0 && Vector4.Dot(_sums[target], value) < 0)
                value = -value;

            _sums[target] += value;
            _counts[target]++;
        }

        for (var element = 0; element < count; element++)
        {
            var value = _counts[element] > 0 ? _sums[element] / _counts[element] : Vector4.Zero;
            if (isOrientation && value.LengthSquared() > 1e-12f)
                value = Vector4.Normalize(value);

            Write(buffer, element, value);
        }

        return buffer;
    }

    /// <summary>How a value was derived, e.g. "Wave averaged from points"; empty when it needed no conversion.</summary>
    public string GetNote(GeometryAttribute attribute, AttributeDomain targetDomain, Reductions reduction = Reductions.Average)
    {
        if (attribute.Domain == targetDomain)
            return string.Empty;

        // Asked on every update; rebuilt only when the answer changes
        var isInt = attribute is GeometryAttribute<int>;
        if (_note.Length > 0 && _noteDomain == attribute.Domain && _noteReduction == reduction && _noteIsInt == isInt && _noteName == attribute.Name)
            return _note;

        _noteDomain = attribute.Domain;
        _noteReduction = reduction;
        _noteIsInt = isInt;
        _noteName = attribute.Name;
        _note = $"{attribute.Name} {GetReductionLabel(attribute, reduction)} {GetDomainLabel(attribute.Domain)}";
        return _note;
    }

    public static string GetReductionLabel(GeometryAttribute attribute, Reductions reduction)
    {
        if (reduction != Reductions.Average)
            return "is the largest value from";

        return attribute is GeometryAttribute<int> ? "taken from" : "averaged from";
    }

    public static string GetDomainLabel(AttributeDomain domain)
    {
        return domain switch
                   {
                       AttributeDomain.Point     => "points",
                       AttributeDomain.Vertex    => "vertices",
                       AttributeDomain.Primitive => "primitives",
                       AttributeDomain.Part      => "parts",
                       _                         => domain.ToString(),
                   };
    }

    private static bool IsLarger(float value, float current, Reductions reduction)
    {
        return reduction == Reductions.LargestMagnitude ? MathF.Abs(value) > MathF.Abs(current) : value > current;
    }

    private static GeometryAttribute? FindOnDomain(GeometryAttributes attributes, string name, AttributeDomain domain)
    {
        for (var index = 0; index < attributes.Count; index++)
        {
            var attribute = attributes[index];
            if (attribute.Domain == domain && string.Equals(attribute.Name, name, StringComparison.OrdinalIgnoreCase))
                return attribute;
        }

        return null;
    }

    /** The element of <paramref name="domain"/> that <paramref name="vertex"/> belongs to; -1 for a primitive outside every part. */
    private int GetElement(Geometry geometry, AttributeDomain domain, int vertex)
    {
        return domain switch
                   {
                       AttributeDomain.Point     => geometry.VertexPoints[vertex],
                       AttributeDomain.Vertex    => vertex,
                       AttributeDomain.Primitive => _vertexPrimitives[vertex],
                       AttributeDomain.Part      => _primitiveParts[_vertexPrimitives[vertex]],
                       _                         => -1,
                   };
    }

    /** Primitive per vertex and part per primitive, rebuilt once per geometry version. */
    private void UpdateVertexOwners(Geometry geometry)
    {
        if (ReferenceEquals(geometry, _ownersGeometry) && geometry.Version == _ownersVersion && _vertexPrimitives.Length >= geometry.VertexCount)
            return;

        _ownersGeometry = geometry;
        _ownersVersion = geometry.Version;
        if (_vertexPrimitives.Length < geometry.VertexCount)
            _vertexPrimitives = new int[geometry.VertexCount];

        if (_primitiveParts.Length < geometry.PrimitiveCount)
            _primitiveParts = new int[geometry.PrimitiveCount];

        for (var primitive = 0; primitive < geometry.PrimitiveCount; primitive++)
        {
            for (var vertex = geometry.PrimitiveVertexOffsets[primitive]; vertex < geometry.PrimitiveVertexOffsets[primitive + 1]; vertex++)
                _vertexPrimitives[vertex] = primitive;
        }

        Array.Fill(_primitiveParts, -1, 0, geometry.PrimitiveCount);
        for (var part = 0; part < geometry.Parts.Length; part++)
        {
            var range = geometry.Parts[part];
            for (var primitive = range.PrimitiveStart; primitive < Math.Min(range.PrimitiveStart + range.PrimitiveCount, geometry.PrimitiveCount); primitive++)
                _primitiveParts[primitive] = part;
        }
    }

    private static GeometryAttribute Create(GeometryAttribute source, AttributeDomain domain, int count)
    {
        return source switch
                   {
                       GeometryAttribute<float>   => new GeometryAttribute<float>(source.Name, domain, count, source.TypeInfo),
                       GeometryAttribute<int>     => new GeometryAttribute<int>(source.Name, domain, count, source.TypeInfo),
                       GeometryAttribute<Vector2> => new GeometryAttribute<Vector2>(source.Name, domain, count, source.TypeInfo),
                       GeometryAttribute<Vector3> => new GeometryAttribute<Vector3>(source.Name, domain, count, source.TypeInfo),
                       GeometryAttribute<Vector4> => new GeometryAttribute<Vector4>(source.Name, domain, count, source.TypeInfo),
                       _                          => throw new NotSupportedException($"Can't convert attributes of type {source.ValueType}"),
                   };
    }

    private static Vector4 Read(GeometryAttribute attribute, int index)
    {
        return attribute switch
                   {
                       GeometryAttribute<float> floats    => new Vector4(floats.Values[index], 0, 0, 0),
                       GeometryAttribute<int> ints        => new Vector4(ints.Values[index], 0, 0, 0),
                       GeometryAttribute<Vector2> vectors => new Vector4(vectors.Values[index], 0, 0),
                       GeometryAttribute<Vector3> vectors => new Vector4(vectors.Values[index], 0),
                       GeometryAttribute<Vector4> vectors => vectors.Values[index],
                       _                                  => Vector4.Zero,
                   };
    }

    private static void Write(GeometryAttribute target, int index, Vector4 value)
    {
        switch (target)
        {
            case GeometryAttribute<float> floats:
                floats.Values[index] = value.X;
                break;
            case GeometryAttribute<int> ints:
                ints.Values[index] = (int)MathF.Round(value.X);
                break;
            case GeometryAttribute<Vector2> vectors:
                vectors.Values[index] = new Vector2(value.X, value.Y);
                break;
            case GeometryAttribute<Vector3> vectors:
                vectors.Values[index] = new Vector3(value.X, value.Y, value.Z);
                break;
            case GeometryAttribute<Vector4> vectors:
                vectors.Values[index] = value;
                break;
        }
    }

    private static readonly AttributeDomain[] _lookupOrder = [AttributeDomain.Point, AttributeDomain.Vertex, AttributeDomain.Primitive, AttributeDomain.Part];

    private Vector4[] _sums = [];
    private int[] _counts = [];
    private int[] _vertexPrimitives = [];
    private int[] _primitiveParts = [];
    private Geometry? _ownersGeometry;
    private int _ownersVersion;
    private string _note = string.Empty;
    private string? _noteName;
    private AttributeDomain _noteDomain;
    private Reductions _noteReduction;
    private bool _noteIsInt;
}
