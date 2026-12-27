#nullable enable
using T3.Core.DataTypes;

namespace Lib.Utils;

/// <summary>Explains to the user why an operator that extrudes closed curves produced nothing.</summary>
internal static class ExtrusionStatus
{
    public static string DescribeEmptyResult(Geometry source, bool front, bool back, bool sides)
    {
        if (!front && !back && !sides)
            return "Front, Back and Sides are all off.";

        var hasCurves = false;
        for (var primitive = 0; primitive < source.PrimitiveCount; primitive++)
        {
            if (source.PrimitiveKind[primitive] != PrimitiveKinds.Curve)
                continue;

            if (source.PrimitiveClosed[primitive])
                return "The curves enclose no area to extrude.";

            hasCurves = true;
        }

        return hasCurves
                   ? "All curves are open. Only closed curves can be extruded."
                   : "The input has polygons, but only closed curves can be extruded.\nFor a rectangle, use [NGonCurve] with 4 sides instead of [QuadGeometry].";
    }
}
