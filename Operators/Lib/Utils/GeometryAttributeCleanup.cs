#nullable enable
using System;
using T3.Core.DataTypes;

namespace Lib.Utils;

/// <summary>Keeps the attribute buffers of a reused output between updates.</summary>
internal static class GeometryAttributeCleanup
{
    /// <summary>
    /// Removes the attributes of an output that its source no longer has. The others stay and are only overwritten, so
    /// an animated input doesn't allocate.
    /// </summary>
    /// <param name="keptMarks">A primitive float attribute that the op writes itself, see <see cref="GeometryFaceMarks"/>.</param>
    public static void RemoveStale(GeometryAttributes output, GeometryAttributes source, string keptMarks = "")
    {
        for (var index = output.Count - 1; index >= 0; index--)
        {
            var attribute = output[index];
            var isMarks = attribute is GeometryAttribute<float> { Domain: AttributeDomain.Primitive }
                          && string.Equals(attribute.Name, keptMarks, StringComparison.OrdinalIgnoreCase);
            if (!isMarks && !Contains(source, attribute))
                output.Remove(attribute.Name, attribute.Domain);
        }
    }

    /// <summary>Whether there is an attribute of the same name, domain and type.</summary>
    public static bool Contains(GeometryAttributes attributes, GeometryAttribute attribute)
    {
        for (var index = 0; index < attributes.Count; index++)
        {
            var candidate = attributes[index];
            if (candidate.Domain == attribute.Domain && candidate.ValueType == attribute.ValueType && candidate.TypeInfo == attribute.TypeInfo
                && string.Equals(candidate.Name, attribute.Name, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }
}
