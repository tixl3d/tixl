#nullable enable
using System;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Runtime.Versioning;
using JeremyAnsel.Media.Dds;
using StbImageSharp;
using T3.Graphics.Compat;
using T3.Graphics;
using SharpDX.WIC;
using T3.Core.Logging;
using T3.Core.Resource;
using T3.Core.Resource.Dds;
using Device = T3.Graphics.Compat.Device;

namespace T3.Core.DataTypes;

public sealed class Texture2D(T3.Graphics.Compat.Texture2D texture) : Texture<T3.Graphics.Compat.Texture2D>(texture)
{
    /// <summary>
    /// How the texels of a cube map map to directions.
    /// </summary>
    public enum CubeMapLayouts
    {
        Standard,

        /** Texels are spaced evenly by angle, which evens out the resolution across a face. */
        EquiAngular,
    }

    public override string Name { get => TextureObject.DebugName ?? string.Empty; set => TextureObject.DebugName = value; }
    public readonly Texture2DDescription Description = texture.Description;

    /// <summary>False if there was no GPU memory left for it: safe to use, but empty until it is recreated.</summary>
    public bool IsAllocated => TextureObject.GpuTexture is { IsAllocated: true };

    /// <summary>
    /// Set by the operator that renders the cube map and read by the ones sampling it. A cube map derived
    /// from another one does not inherit it.
    /// </summary>
    public CubeMapLayouts CubeMapLayout { get; set; }

    /// <summary>
    /// Depth, normals, velocity and camera rendered together with this image, set by the render op that produced it.
    /// The slot type stays Texture2D, so every image input accepts it; bundle-aware ops read the extra buffers from here.
    /// </summary>
    public T3.Core.Rendering.RenderBundle? Bundle { get; set; }

    [SupportedOSPlatform("windows")]
    public static Texture2D CreateFromBitmap(Device device, BitmapSource bitmapSource)
    {
        var stride = bitmapSource.Size.Width * 4;
        // WIC writes into its own stream type, so this one stays SharpDX.
        using var buffer = new SharpDX.DataStream(bitmapSource.Size.Height * stride, true, true);
        bitmapSource.CopyPixels(stride, buffer);

        return CreateFromRgba(device, bitmapSource.Size.Width, bitmapSource.Size.Height, buffer.DataPointer);
    }

    /// <summary>
    /// Creates a texture from tightly packed RGBA8 pixels. The caller owns the memory; it is only read while
    /// this runs.
    /// </summary>
    public static unsafe Texture2D CreateFromRgba(Device device, int width, int height, ReadOnlySpan<byte> rgba)
    {
        fixed (byte* pixels = rgba)
        {
            return CreateFromRgba(device, width, height, (IntPtr)pixels);
        }
    }

    private static Texture2D CreateFromRgba(Device device, int width, int height, IntPtr rgba)
    {
        return CreateWithMips(device, width, height, Format.R8G8B8A8_UNorm, 4, rgba);
    }

    private static Texture2D CreateWithMips(Device device, int width, int height, Format format, int bytesPerPixel, IntPtr pixels)
    {
        var stride = width * bytesPerPixel;
        var mipLevels = (int)Math.Log(width, 2.0) + 1;
        var texDesc = new Texture2DDescription
                          {
                              Width = width,
                              Height = height,
                              ArraySize = 1,
                              BindFlags = BindFlags.ShaderResource | BindFlags.RenderTarget,
                              Usage = ResourceUsage.Default,
                              CpuAccessFlags = CpuAccessFlags.None,
                              Format = format,
                              MipLevels = mipLevels,
                              OptionFlags = ResourceOptionFlags.GenerateMipMaps,
                              SampleDescription = new SampleDescription(1, 0),
                          };

        // Only level 0 has pixels; the coarser levels are filtered down from it on the GPU right away, so
        // anything that samples the image small (a thumbnail, a card, a minifying shader) sees the picture.
        var dataRectangles = new DataRectangle[mipLevels];
        for (var i = 0; i < mipLevels; i++)
        {
            dataRectangles[i] = new DataRectangle(pixels, stride);
            stride /= 2;
        }

        var dxTexture = new T3.Graphics.Compat.Texture2D(device, texDesc, dataRectangles);
        if (mipLevels > 1)
        {
            using var srv = new ShaderResourceView(device, dxTexture);
            device.ImmediateContext.GenerateMips(srv);
        }

        return new Texture2D(dxTexture);
    }

    public static Texture2D CreateTexture2D(Texture2DDescription description, DataRectangle[]? dataRectangles = null)
    {
        var dxTexture = new T3.Graphics.Compat.Texture2D(ResourceManager.Device, description, dataRectangles);
        return new Texture2D(dxTexture);
    }

    internal static bool TryLoadFromStream(FileStream stream, [NotNullWhen(true)] out Texture2D? texture,
                                           [NotNullWhen(false)] out string? failureReason)
    {
        var extension = Path.GetExtension(stream.Name);
        if (string.Equals(extension, ".dds", StringComparison.OrdinalIgnoreCase))
        {
            var ddsFile = DdsFile.FromStream(stream);
            try
            {
                DdsDirectX.CreateTexture(ddsFile, ResourceManager.Device, ResourceManager.Device.ImmediateContext, out var dxTextureResource, out var srv);
                srv?.Dispose();
                var dxTex = (T3.Graphics.Compat.Texture2D)dxTextureResource;
                texture = new Texture2D(dxTex);
            }
            catch (Exception e)
            {
                failureReason = $"Failed to create texture from DDS: {e}";
                texture = null;
                return false;
            }
        }
        else
        {
            if (!TryCreateFromStream(stream, out texture, out failureReason))
            {
                failureReason = "Failed to create texture";
                return false;
            }
        }
        
        failureReason = null;
        return true;
    }

    /// <summary>
    /// Decodes an image of any format stb reads — png, jpg, bmp, tga, psd, gif, Radiance hdr — into a texture. Also
    /// used for the images embedded in a glTF file, which arrive as bytes rather than as a file.
    /// </summary>
    public static bool TryCreateFromStream(Stream stream, [NotNullWhen(true)] out Texture2D? texture, [NotNullWhen(false)] out string? failureReason)
    {
        try
        {
            using var memory = new MemoryStream();
            stream.CopyTo(memory);
            if (IsRadianceHdr(memory.GetBuffer().AsSpan(0, (int)memory.Length)))
                return TryCreateFromHdr(memory.ToArray(), out texture, out failureReason);

            var bytes = RemoveBmpGapBeforePixels(memory.ToArray());
            var image = ImageResult.FromMemory(bytes, StbImageSharp.ColorComponents.RedGreenBlueAlpha);
            if (image.Width <= 0 || image.Height <= 0)
            {
                texture = null;
                failureReason = "Image has no pixels";
                return false;
            }

            texture = CreateFromRgba(ResourceManager.Device, image.Width, image.Height, image.Data);
            failureReason = null;
            return true;
        }
        catch (Exception e)
        {
            failureReason = e.Message;
            Log.Info($"Info: couldn't access file: {e.Message}.");
            texture = null;
            return false;
        }
    }

    private static bool IsRadianceHdr(ReadOnlySpan<byte> bytes)
    {
        return bytes.StartsWith("#?RADIANCE"u8) || bytes.StartsWith("#?RGBE"u8);
    }

    /// <summary>
    /// Keeps the radiance above 1 that environment maps need: the image becomes a half float texture instead of
    /// being clipped to 8 bits.
    /// </summary>
    private static unsafe bool TryCreateFromHdr(byte[] bytes, [NotNullWhen(true)] out Texture2D? texture, [NotNullWhen(false)] out string? failureReason)
    {
        var image = ImageResultFloat.FromMemory(bytes, StbImageSharp.ColorComponents.RedGreenBlueAlpha);
        if (image.Width <= 0 || image.Height <= 0)
        {
            texture = null;
            failureReason = "Image has no pixels";
            return false;
        }

        var source = image.Data;
        var halves = new Half[source.Length];
        for (var index = 0; index < source.Length; index++)
        {
            halves[index] = (Half)Math.Min(source[index], (float)Half.MaxValue);
        }

        fixed (Half* pixels = halves)
        {
            texture = CreateWithMips(ResourceManager.Device, image.Width, image.Height, Format.R16G16B16A16_Float, 8, (IntPtr)pixels);
        }

        failureReason = null;
        return true;
    }

    /// <summary>
    /// stb skips the bytes between the header and the pixel data twice for 16, 24 and 32 bit BMPs. Files that keep
    /// an unused palette there (some editors write 1024 bytes of it) decode misaligned: the channels rotate and
    /// the image shifts sideways. Cutting the gap out and pointing the pixel offset right behind the header fixes it.
    /// </summary>
    private static byte[] RemoveBmpGapBeforePixels(byte[] bytes)
    {
        const int fileHeaderSize = 14;
        if (bytes.Length < fileHeaderSize + 40 || bytes[0] != (byte)'B' || bytes[1] != (byte)'M')
            return bytes;

        var pixelOffset = BitConverter.ToInt32(bytes, 10);
        var infoHeaderSize = BitConverter.ToInt32(bytes, 14);
        var bitsPerPixel = BitConverter.ToUInt16(bytes, 28);
        var compression = BitConverter.ToInt32(bytes, 30);
        if (infoHeaderSize < 40 || bitsPerPixel < 16)
            return bytes;

        // With a 40 byte header the channel masks of BI_BITFIELDS (3) and BI_ALPHABITFIELDS (6) follow it.
        const int biBitFields = 3;
        const int biAlphaBitFields = 6;
        var maskBytes = infoHeaderSize == 40
                            ? compression == biBitFields ? 12 : compression == biAlphaBitFields ? 16 : 0
                            : 0;
        var pixelStart = fileHeaderSize + infoHeaderSize + maskBytes;
        if (pixelOffset <= pixelStart || pixelOffset > bytes.Length)
            return bytes;

        var gap = pixelOffset - pixelStart;
        var compacted = new byte[bytes.Length - gap];
        Array.Copy(bytes, 0, compacted, 0, pixelStart);
        Array.Copy(bytes, pixelOffset, compacted, pixelStart, bytes.Length - pixelOffset);
        BitConverter.TryWriteBytes(compacted.AsSpan(2), compacted.Length);
        BitConverter.TryWriteBytes(compacted.AsSpan(10), pixelStart);
        return compacted;
    }
}
public sealed class Texture3D(T3.Graphics.Compat.Texture3D texture) : Texture<T3.Graphics.Compat.Texture3D>(texture)
{
    public override string Name { get => TextureObject.DebugName ?? string.Empty; set => TextureObject.DebugName = value; }
    public readonly Texture3DDescription Description = texture.Description;

    public static Texture3D CreateTexture3D(Texture3DDescription description)
    {
        var dxTexture = new T3.Graphics.Compat.Texture3D(ResourceManager.Device, description);
        return new Texture3D(dxTexture);
    }
}

public abstract class Texture<T>(T texture) : AbstractTexture(texture)
    where T : T3.Graphics.Compat.Resource
{
    public static implicit operator T(Texture<T> texture) => texture.TextureObject;
    [return: NotNullIfNotNull(nameof(texture))]
    public static implicit operator T3.Graphics.Compat.Resource?(Texture<T>? texture) => texture?.TextureObject;
    protected readonly T TextureObject = texture;
    public bool IsDisposed => TextureObject.IsDisposed;
}

public abstract class AbstractTexture(T3.Graphics.Compat.Resource resource) : IDisposable
{
    private readonly T3.Graphics.Compat.Resource _resource = resource;
    private IDisposable? _disposable = resource;
    public abstract string Name { get; set; }

    public static implicit operator T3.Graphics.Compat.Resource(AbstractTexture texture) => texture._resource;

    public void Dispose()
    {
        _disposable?.Dispose();
        _disposable = null;
        GC.SuppressFinalize(this);
    }
    
    ~AbstractTexture()
    {
        Dispose();
    }
}

public static class TextureViews
{
    

    public static void CreateShaderResourceView<T>(this T resource, [NotNullWhen(true)] ref ShaderResourceView? shaderResourceView, string? name)
    where T : AbstractTexture
    {
        CreateTextureView(resource, ref shaderResourceView, 
                                    constructor: (device, texture) => new ShaderResourceView(device, texture), name: name);
    }

    public static void CreateRenderTargetView<T>(this T resource, ref RenderTargetView? renderTargetView, string? name)
        where T : AbstractTexture
    {
        CreateTextureView(resource, ref renderTargetView, 
                             constructor: (device, texture) => new RenderTargetView(device, texture), name: name);
    }

    public static void CreateUnorderedAccessView<T>(this T resource, ref UnorderedAccessView? unorderedAccessView, string? name)
        where T : AbstractTexture
    {
        CreateTextureView(resource, ref unorderedAccessView, 
                             constructor: (device, texture) => new UnorderedAccessView(device, texture), name: name);
    }
    
    private static void CreateTextureView<T>(AbstractTexture resource, ref T? view, Func<Device, AbstractTexture, T> constructor, string? name) where T : ResourceView
    {
        view?.Dispose();
        view = constructor(ResourceManager.Device, resource);
        view.DebugName = name;
    }
}