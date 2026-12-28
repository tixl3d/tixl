#nullable enable
using System;

namespace Lib.Utils;

/// <summary>Where an edge crosses a plane, from the signed distances of its ends. Shared by the ops that cut polygons.</summary>
internal static class PlaneCrossing
{
    /// <summary>
    /// True only when the edge passes from one side of the plane to the other without either end lying within the
    /// tolerance of it.
    /// </summary>
    public static bool IsStrict(float currentDistance, float nextDistance, float epsilon)
    {
        return (currentDistance < -epsilon && nextDistance > epsilon)
               || (currentDistance > epsilon && nextDistance < -epsilon);
    }

    /// <returns>0 at the current end, 1 at the next.</returns>
    public static float GetFraction(float currentDistance, float nextDistance)
    {
        return Math.Clamp(currentDistance / (currentDistance - nextDistance), 0f, 1f);
    }
}
