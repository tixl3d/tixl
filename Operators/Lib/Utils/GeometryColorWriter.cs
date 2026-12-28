#nullable enable
using System;
using System.Numerics;
using T3.Core.DataTypes;

namespace Lib.Utils;

/// <summary>
/// Prepares the output of an op that writes colors: it shares everything with the source but has a single Color
/// attribute, which starts with the old colors. Reuse one per op.
/// </summary>
internal sealed class GeometryColorWriter
{
    public Geometry Output { get; } = new();

    /// <summary>
    /// Vertices hold colors of every other domain without loss: hard borders between faces as well as soft point
    /// colors. Only loose points have none.
    /// </summary>
    public static AttributeDomain GetLosslessDomain(Geometry source)
    {
        return source.VertexCount > 0 ? AttributeDomain.Vertex : AttributeDomain.Point;
    }

    /// <returns>The colors of the output, one per element of <paramref name="domain"/>; white without old colors.</returns>
    public Vector4[] Begin(Geometry source, AttributeDomain domain)
    {
        Output.Positions = source.Positions;
        Output.PrimitiveVertexOffsets = source.PrimitiveVertexOffsets;
        Output.VertexPoints = source.VertexPoints;
        Output.PrimitiveKind = source.PrimitiveKind;
        Output.PrimitiveClosed = source.PrimitiveClosed;
        Output.Parts = source.Parts;
        Output.Attributes.Clear();
        for (var index = 0; index < source.Attributes.Count; index++)
        {
            var attribute = source.Attributes[index];
            if (!IsColor(attribute))
                Output.Attributes.Add(attribute);
        }

        var count = GeometryElements.GetCount(source, domain);
        if (_colors.Domain != domain)
            _colors = new GeometryAttribute<Vector4>(GeometryAttributeNames.Color, domain, count);

        _colors.Resize(count);
        Array.Fill(_colors.Values, Vector4.One, 0, count);
        if (domain == AttributeDomain.Vertex)
            ReadVertexColors(source, _colors.Values);
        else if (source.Attributes.TryGet<Vector4>(GeometryAttributeNames.Color, domain, out var old))
            Array.Copy(old.Values, _colors.Values, Math.Min(count, old.Values.Length));

        Output.Attributes.Add(_colors);
        Output.InvalidateTopologyCaches();
        return _colors.Values;
    }

    /// <summary>Whether Color exists on another domain, where it could hide colors written to <paramref name="domain"/>.</summary>
    public static bool HasColorsOutside(Geometry source, AttributeDomain domain)
    {
        for (var index = 0; index < source.Attributes.Count; index++)
        {
            if (IsColor(source.Attributes[index]) && source.Attributes[index].Domain != domain)
                return true;
        }

        return false;
    }

    /** Looks the colors up in the same order as drawing does. Vertices outside every part keep their value. */
    private static void ReadVertexColors(Geometry source, Vector4[] colors)
    {
        var attributes = source.Attributes;
        var offsets = source.PrimitiveVertexOffsets;
        if (attributes.TryGet<Vector4>(GeometryAttributeNames.Color, AttributeDomain.Vertex, out var vertexColors))
        {
            Array.Copy(vertexColors.Values, colors, Math.Min(source.VertexCount, vertexColors.Values.Length));
        }
        else if (attributes.TryGet<Vector4>(GeometryAttributeNames.Color, AttributeDomain.Point, out var pointColors))
        {
            for (var vertex = 0; vertex < source.VertexCount; vertex++)
                colors[vertex] = pointColors.Values[source.VertexPoints[vertex]];
        }
        else if (attributes.TryGet<Vector4>(GeometryAttributeNames.Color, AttributeDomain.Primitive, out var primitiveColors))
        {
            for (var primitive = 0; primitive < source.PrimitiveCount; primitive++)
                Array.Fill(colors, primitiveColors.Values[primitive], offsets[primitive], offsets[primitive + 1] - offsets[primitive]);
        }
        else if (attributes.TryGet<Vector4>(GeometryAttributeNames.Color, AttributeDomain.Part, out var partColors))
        {
            for (var index = 0; index < source.Parts.Length; index++)
            {
                var part = source.Parts[index];
                var start = offsets[part.PrimitiveStart];
                Array.Fill(colors, partColors.Values[index], start, offsets[part.PrimitiveStart + part.PrimitiveCount] - start);
            }
        }
    }

    private static bool IsColor(GeometryAttribute attribute)
    {
        return string.Equals(attribute.Name, GeometryAttributeNames.Color, StringComparison.OrdinalIgnoreCase);
    }

    private GeometryAttribute<Vector4> _colors = new(GeometryAttributeNames.Color, AttributeDomain.Vertex, 0);
}
