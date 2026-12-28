#nullable enable
using System;
using T3.Core.DataTypes;

namespace Lib.Utils;

/// <summary>
/// Writes the "Set Attributes" of ops that create faces: a primitive float attribute that is 1 on some of them, e.g.
/// the walls of an extrusion, so later ops can select them by name.
/// </summary>
internal static class GeometryFaceMarks
{
    /// <summary>Raises the attribute to the marks. Values it already has stay, so two kinds of faces can share a name.</summary>
    /// <param name="attributeName">Empty writes nothing.</param>
    public static void Add(Geometry target, string attributeName, ReadOnlySpan<float> marks)
    {
        if (attributeName.Length == 0)
            return;

        var attributes = target.Attributes;
        if (!attributes.TryGet<float>(attributeName, AttributeDomain.Primitive, out var attribute))
        {
            // An attribute of another type would be a second one with the same name
            attributes.Remove(attributeName, AttributeDomain.Primitive);
            attribute = attributes.GetOrCreate<float>(attributeName, AttributeDomain.Primitive, marks.Length);
        }

        var values = attribute.Values;
        for (var face = 0; face < marks.Length; face++)
            values[face] = MathF.Max(values[face], marks[face]);

        // The same name on points or parts would win over the marks in ops that look there first
        for (var index = attributes.Count - 1; index >= 0; index--)
        {
            if (IsSameOnOtherDomain(attributes[index], attributeName))
                attributes.Remove(attributes[index].Name, attributes[index].Domain);
        }
    }

    /// <summary>
    /// Whether an op replaced this attribute of its source with marks on the faces. Primitives that are passed through
    /// must not bring it back.
    /// </summary>
    public static bool IsReplaced(GeometryAttributes result, GeometryAttribute sourceAttribute)
    {
        return IsSameOnOtherDomain(sourceAttribute, sourceAttribute.Name)
               && result.TryGet<float>(sourceAttribute.Name, AttributeDomain.Primitive, out _);
    }

    private static bool IsSameOnOtherDomain(GeometryAttribute attribute, string name)
    {
        return attribute.Domain != AttributeDomain.Primitive
               && attribute is GeometryAttribute<float>
               && string.Equals(attribute.Name, name, StringComparison.OrdinalIgnoreCase);
    }
}
