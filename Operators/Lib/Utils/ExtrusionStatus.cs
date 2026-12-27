#nullable enable
using T3.Core.DataTypes;

namespace Lib.Utils;

/// <summary>Explains to the user why an operator that extrudes closed curves produced nothing.</summary>
internal static class ExtrusionStatus
{
    /// <param name="selection">Selection of primitives. If it excludes all closed curves, that is no problem and the result is empty.</param>
    public static string DescribeEmptyResult(Geometry source, bool front, bool back, bool sides, GeometrySelection selection)
    {
        if (!front && !back && !sides)
            return "Front, Back and Sides are all off.";

        var hasCurves = false;
        var hasUnselected = false;
        for (var primitive = 0; primitive < source.PrimitiveCount; primitive++)
        {
            if (source.PrimitiveKind[primitive] != PrimitiveKinds.Curve)
                continue;

            if (source.PrimitiveClosed[primitive])
            {
                if (selection.IsSelected(primitive))
                    return "The curves enclose no area to extrude.";

                hasUnselected = true;
            }

            hasCurves = true;
        }

        if (hasUnselected)
            return string.Empty;

        return hasCurves
                   ? "All curves are open. Only closed curves can be extruded."
                   : "The input has polygons, but only closed curves can be extruded.\nUse [ExtrudeFaces] for polygons.";
    }
}
