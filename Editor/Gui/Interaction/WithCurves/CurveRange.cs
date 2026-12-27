#nullable enable
using T3.Core.Animation;
using T3.Core.DataTypes;

namespace T3.Editor.Gui.Interaction.WithCurves;

/// <summary>
/// The part of a curve its operator actually uses. The curve editor frames, indicates and limits edits to this range.
/// </summary>
/// <remarks>Only editing is limited: stored curves and sampled values are never clamped.</remarks>
public enum CurveRanges
{
    /// <summary>No limits, e.g. for curves sampled at any time.</summary>
    Free,

    /// <summary>Keys stay within 0..1 horizontally. Values are free, but snap to 0 and 1.</summary>
    NormalizedX,

    /// <summary>Keys stay within 0..1 on both axes.</summary>
    NormalizedXY,
}

internal static class CurveRangeLimits
{
    internal static string GetLabel(CurveRanges range)
    {
        return range switch
                   {
                       CurveRanges.NormalizedX  => "Normalized X",
                       CurveRanges.NormalizedXY => "Normalized XY",
                       _                        => "Free",
                   };
    }

    /// <summary>
    /// Moves a value onto 0 or 1 if it is closer than the threshold.
    /// </summary>
    internal static double SnapToEdges(double value, double threshold)
    {
        if (Math.Abs(value) < threshold)
            return 0;

        return Math.Abs(value - 1) < threshold ? 1 : value;
    }

    /// <summary>
    /// Limits the shared movement of the selected keys, so that they keep their distances when one reaches the edge.
    /// </summary>
    internal static void LimitMovement(CurveRanges range, Curve curve, VersionedKeyframeSet selectedKeys, ref double dt, ref double dv)
    {
        if (range == CurveRanges.Free || selectedKeys.Count == 0)
            return;

        var minU = double.PositiveInfinity;
        var maxU = double.NegativeInfinity;
        var minValue = double.PositiveInfinity;
        var maxValue = double.NegativeInfinity;
        foreach (var key in selectedKeys)
        {
            minU = Math.Min(minU, key.U);
            maxU = Math.Max(maxU, key.U);
            minValue = Math.Min(minValue, key.Value);
            maxValue = Math.Max(maxValue, key.Value);
        }

        dt = LimitToUnitRange(dt, minU, maxU);
        if (range == CurveRanges.NormalizedXY)
            dv = LimitToUnitRange(dv, minValue, maxValue);

        // Two keys can't share a time. Stop just short, on the side the selection comes from.
        var step = -Math.Sign(dt) * KeyTimeStep;
        while (Math.Abs(dt) > KeyTimeStep / 2 && HitsUnselectedKey(curve, selectedKeys, dt))
        {
            dt += step;
        }
    }

    /** A selection wider than the range can't fit, so it stays free to move. */
    private static double LimitToUnitRange(double delta, double min, double max)
    {
        return max - min > 1 ? delta : Math.Clamp(delta, -min, Math.Max(-min, 1 - max));
    }

    private static bool HitsUnselectedKey(Curve curve, VersionedKeyframeSet selectedKeys, double dt)
    {
        var keys = curve.Keys;
        foreach (var selectedKey in selectedKeys)
        {
            var newU = selectedKey.U + dt;
            for (var index = 0; index < keys.Count; index++)
            {
                var key = keys[index];
                if (Math.Abs(key.U - newU) < KeyTimeStep * 0.75 && !selectedKeys.Contains(key))
                    return true;
            }
        }

        return false;
    }

    /** Key times are rounded to four decimals. */
    private const double KeyTimeStep = 0.0001;
}
