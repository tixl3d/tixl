using System;
using T3.Core.DataTypes;
using T3.Core.Operator.Interfaces;
using T3.Core.Resource;
using T3.Graphics;

namespace Lib.Utils;

/// <summary>What textures cost, and how much GPU memory is left for them.</summary>
internal static class GpuTextureMemory
{
    /// <summary>Roughly what the texture needs, whether or not it could be allocated.</summary>
    public static long GetRequiredBytes(Texture2D texture)
    {
        if (texture == null)
            return 0;

        var description = texture.Description;
        var bytes = (long)description.Width * description.Height
                    * Math.Max(1, description.ArraySize)
                    * Math.Max(1, FormatSizes.BytesPerPixel(description.Format))
                    * Math.Max(1, description.SampleDescription.Count);

        // A full mip chain adds a third.
        return description.MipLevels > 1 ? bytes * 4 / 3 : bytes;
    }

    /// <summary>What the texture really holds: nothing if its allocation failed.</summary>
    public static long GetAllocatedBytes(Texture2D texture)
    {
        return texture is { IsAllocated: true } ? GetRequiredBytes(texture) : 0;
    }

    /// <summary>
    /// How far usage is above the user's limit, 0 below it. Always 0 on backends that don't report a budget
    /// (Direct3D 11, where the driver pages to system memory on its own).
    /// </summary>
    public static long GetBytesOverLimit()
    {
        var report = ResourceManager.Device.Backend.QueryMemory();
        if (report.BudgetBytes <= 0)
            return 0;

        return Math.Max(0, report.UsedBytes - (long)(report.BudgetBytes * (double)ReleasableGpuResources.MemoryLimitFraction));
    }

    public static bool HasRoomFor(long bytes)
    {
        var report = ResourceManager.Device.Backend.QueryMemory();
        return report.BudgetBytes <= 0 || report.UsedBytes + bytes <= report.BudgetBytes;
    }
}
