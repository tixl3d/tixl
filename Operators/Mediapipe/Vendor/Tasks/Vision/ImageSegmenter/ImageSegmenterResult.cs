using Mediapipe.Framework;
using Mediapipe.Framework.Formats;

namespace Mediapipe.Tasks.Vision.ImageSegmenter;

/// <summary>
///     Dispose after reading the masks. Copies share the same native images.
/// </summary>
public readonly struct ImageSegmenterResult : IDisposable
{
    /// <summary>
    ///     multiple masks of float image where, for each mask,
    ///     each pixel represents the prediction confidence, usually in the [0, 1] range.
    /// </summary>
    public readonly List<Image>? ConfidenceMasks;

    /// <summary>
    ///     a category mask of uint8 image where each pixel represents the class
    ///     which the pixel in the original image was predicted to belong to.
    /// </summary>
    public readonly Image? CategoryMask;

    internal ImageSegmenterResult(List<Image>? confidenceMasks, Image? categoryMask, Packet<Image>? categoryPacket = null)
    {
        ConfidenceMasks = confidenceMasks;
        CategoryMask = categoryMask;
        _categoryPacket = categoryPacket;
    }

    public static ImageSegmenterResult Alloc(bool outputConfidenceMasks = false)
    {
        List<Image>? confidenceMasks = outputConfidenceMasks ? new List<Image>() : null;
        return new ImageSegmenterResult(confidenceMasks, null);
    }

    public void Dispose()
    {
        CategoryMask?.Dispose();
        _categoryPacket?.Dispose();
        if (ConfidenceMasks == null)
            return;

        foreach (var mask in ConfidenceMasks)
            mask.Dispose();
        ConfidenceMasks.Clear();
    }

    /// <summary>Copies the list, but shares the images and their lifetime with this result.</summary>
    public void CloneTo(ref ImageSegmenterResult destination)
    {
        List<Image>? dstConfidenceMasks = destination.ConfidenceMasks;
        dstConfidenceMasks?.Clear();
        if (ConfidenceMasks != null)
        {
            dstConfidenceMasks ??= new List<Image>(ConfidenceMasks.Count);
            dstConfidenceMasks.Clear();
            dstConfidenceMasks.AddRange(ConfidenceMasks);
        }

        destination = new ImageSegmenterResult(dstConfidenceMasks, CategoryMask, _categoryPacket);
    }

    /** Unlike the vector entries, CategoryMask borrows its image from the packet. */
    private readonly Packet<Image>? _categoryPacket;
}