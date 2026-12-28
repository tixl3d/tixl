using System.Runtime.InteropServices;
using T3.Graphics.Compat;
using T3.Graphics;
using SpoutDX;
using T3.Core.Output;
using T3.Core.Output.Streaming;
using DeviceContext = OpenGL.DeviceContext;
using DXTexture2D = T3.Graphics.Compat.Texture2D;

namespace Lib.Utils;

/// <summary>
/// One Spout sender: the native SpoutDX object plus the shared-texture copies it sends from. Used by the
/// <c>SpoutOutput</c> op and offered to the output setup through <see cref="SpoutStreamProvider"/>, so both
/// paths share one implementation. The OpenGL context Spout needs is process-wide and refcounted across senders.
/// </summary>
internal sealed class SpoutSender : IOutputStreamSender
{
    /// <summary>
    /// One texture seen from both sides: created shared on Spout's Direct3D device and imported into TiXL's
    /// backend, so a copy into <see cref="Imported"/> lands in what Spout sends as <see cref="SpoutTexture"/>.
    /// </summary>
    private readonly record struct LinkedTexture(SharpDX.Direct3D11.Texture2D Native, DXTexture2D Imported, ID3D11Texture2D SpoutTexture);

    public SpoutSender(string name)
    {
        _requestedName = name;
        _senderName = name;
        _instanceCount++;
    }

    /// <summary>The name Spout actually chose — differs from the requested one when it was already taken.</summary>
    public string Name => _senderName;

    public string LastError => _lastError;

    /// <summary>
    /// Spout has no frame-rate notion and shares the texture as it is. Alpha needs no handling here: the host
    /// composites the output with or without transparency and passes that texture in.
    /// </summary>
    public void Configure(OutputStreamSettings settings)
    {
    }

    /// <summary>Re-targets the sender; takes effect on the next <see cref="Send"/>.</summary>
    public void Rename(string name)
    {
        _requestedName = name;
    }

    public bool Send(Texture2D frame)
    {
        if (frame == null)
            return false;

        int width, height;
        Texture2DDescription currentDesc;
        try
        {
            currentDesc = frame.Description;
            if (currentDesc.Format != _previousFormat)
            {
                _conversionWarning = false;
                _previousFormat = currentDesc.Format;
            }

            width = currentDesc.Width;
            height = currentDesc.Height;
            if (!Initialize(_requestedName, (uint)width, (uint)height))
                return false;
        }
        catch (InvalidOperationException e)
        {
            _lastError = "Initialization of Spout failed. Are Spout.dll and SpoutDX.dll present in the executable folder?";
            Log.Debug(_lastError);
            Log.Debug(e.ToString());
            ReleaseSpout();
            return false;
        }
        catch (Exception e)
        {
            _lastError = e.Message;
            Log.Debug(e.ToString());
            ReleaseSpout();
            return false;
        }

        var device = ResourceManager.Device;

        if (device.NativePointer == IntPtr.Zero)
            return SendThroughShareHandle(frame, currentDesc);

        try
        {
            // Shared copies of the frame, so the sender never reads a texture the graph is still writing.
            if (_sharedImages.Count == 0
                || _sharedImages[0].Description.Format != currentDesc.Format
                || _sharedImages[0].Description.Width != currentDesc.Width
                || _sharedImages[0].Description.Height != currentDesc.Height
                || _sharedImages[0].Description.MipLevels != 1)
            {
                var imageDesc = new Texture2DDescription
                                    {
                                        BindFlags = BindFlags.ShaderResource,
                                        Format = currentDesc.Format,
                                        Width = currentDesc.Width,
                                        Height = currentDesc.Height,
                                        MipLevels = 1,
                                        SampleDescription = new SampleDescription(1, 0),
                                        Usage = ResourceUsage.Default,
                                        OptionFlags = ResourceOptionFlags.Shared,
                                        CpuAccessFlags = CpuAccessFlags.None,
                                        ArraySize = 1
                                    };
                DisposeTextures();
                for (var i = 0; i < NumTextureEntries; ++i)
                    _sharedImages.Add(new Texture2D(new DXTexture2D(device, imageDesc)));

                _currentIndex = 0;
            }

            if (_spoutDX == null || width == 0 || height == 0 || _width != width || _height != height)
                return false;

            var immediateContext = device.ImmediateContext;
            var readableImage = _sharedImages[_currentIndex];
            immediateContext.CopyResource((DXTexture2D)frame, readableImage);
            _currentIndex = (_currentIndex + 1) % NumTextureEntries;

            DXTexture2D dxTex;
            if (readableImage.Description.Format != Format.B8G8R8A8_UNorm &&
                readableImage.Description.Format != Format.B8G8R8A8_Typeless &&
                readableImage.Description.Format != Format.R8G8B8A8_UNorm &&
                readableImage.Description.Format != Format.R16G16B16A16_UNorm &&
                readableImage.Description.Format != Format.R16G16B16A16_Typeless &&
                readableImage.Description.Format != Format.R16G16B16A16_Float)
            {
                if (!_conversionWarning)
                {
                    Log.Debug($"Spout doesn't support {readableImage.Description.Format}, trying to fallback to R16G16B16A16_Float");
                    _conversionWarning = true;
                }

                dxTex = (DXTexture2D)_textureConverter.ConvertToCpuReadableBgra(readableImage);
            }
            else
            {
                dxTex = (DXTexture2D)readableImage;
            }

            if (dxTex != null)
            {
                _texture = ID3D11Texture2D.__CreateInstance((IntPtr)dxTex.NativePointer);
                _spoutDX.SendTexture(_texture);
            }

            _lastError = string.Empty;
        }
        catch (Exception e)
        {
            _lastError = "Texture sending failed: " + e.Message;
            Log.Debug("Texture sending failed : " + e);
            return false;
        }
        finally
        {
            _texture?.Dispose();
        }

        return true;
    }

    public void Dispose()
    {
        DisposeTextures();
        ReleaseSpout();
        _textureConverter.Dispose();

        if (_instanceCount > 0)
            --_instanceCount;

        if (_instanceCount <= 0)
        {
            _device?.Dispose();
            _device = null;
            _deviceContext?.MakeCurrent(IntPtr.Zero);
            _deviceContext?.Dispose();
            _deviceContext = null;
            _initialized = false;
        }
    }

    /// <summary>
    /// The path for a backend with no Direct3D device to hand to Spout: Spout runs its own, and frames reach
    /// it through textures that device shares and TiXL's backend imports.
    /// </summary>
    private bool SendThroughShareHandle(Texture2D frame, in Texture2DDescription frameDescription)
    {
        try
        {
            var format = frameDescription.Format;

            if (format != Format.B8G8R8A8_UNorm
                && format != Format.R8G8B8A8_UNorm
                && format != Format.R16G16B16A16_UNorm
                && format != Format.R16G16B16A16_Float)
            {
                _lastError = $"Spout can't send {format} here. Use an 8 or 16 bit RGBA format.";
                if (!_conversionWarning)
                {
                    Log.Warning(_lastError);
                    _conversionWarning = true;
                }

                return false;
            }

            if (_linkedTextures.Count == 0
                || _linkedTextures[0].Imported.Description.Format != format
                || _linkedTextures[0].Imported.Description.Width != frameDescription.Width
                || _linkedTextures[0].Imported.Description.Height != frameDescription.Height)
            {
                if (!CreateLinkedTextures(frameDescription.Width, frameDescription.Height, format))
                    return false;
            }

            ResourceManager.Device.ImmediateContext.CopyResource((DXTexture2D)frame, _linkedTextures[_linkedIndex].Imported);
            _linkedIndex = (_linkedIndex + 1) % LinkedTextureCount;

            // This frame's copy only runs once the frame is submitted, and the backend guarantees completion
            // just for the frame before the previous one. So Spout gets the oldest texture of the ring.
            if (_linkedWriteCount < LinkedTextureCount - 1)
            {
                _linkedWriteCount++;
                return true;
            }

            _spoutDX.SendTexture(_linkedTextures[_linkedIndex].SpoutTexture);
            _lastError = string.Empty;
            return true;
        }
        catch (Exception e)
        {
            _lastError = "Texture sending failed: " + e.Message;
            Log.Debug("Texture sending failed : " + e);
            return false;
        }
    }

    private bool CreateLinkedTextures(int width, int height, Format format)
    {
        DisposeLinkedTextures();

        var spoutDevicePointer = _spoutDX.DX11Device?.__Instance ?? IntPtr.Zero;
        if (spoutDevicePointer == IntPtr.Zero)
        {
            _lastError = "Spout has no Direct3D device.";
            return false;
        }

        // The wrapper releases on dispose without having taken a reference, so one is added for it.
        Marshal.AddRef(spoutDevicePointer);
        using var spoutDevice = new SharpDX.Direct3D11.Device(spoutDevicePointer);

        var nativeDescription = new SharpDX.Direct3D11.Texture2DDescription
                                    {
                                        Width = width,
                                        Height = height,
                                        MipLevels = 1,
                                        ArraySize = 1,
                                        Format = (SharpDX.DXGI.Format)format,
                                        SampleDescription = new SharpDX.DXGI.SampleDescription(1, 0),
                                        Usage = SharpDX.Direct3D11.ResourceUsage.Default,
                                        BindFlags = SharpDX.Direct3D11.BindFlags.RenderTarget | SharpDX.Direct3D11.BindFlags.ShaderResource,
                                        OptionFlags = SharpDX.Direct3D11.ResourceOptionFlags.Shared,
                                    };

        var importedDescription = new Texture2DDescription
                                      {
                                          BindFlags = BindFlags.ShaderResource | BindFlags.RenderTarget,
                                          Format = format,
                                          Width = width,
                                          Height = height,
                                          MipLevels = 1,
                                          SampleDescription = new SampleDescription(1, 0),
                                          Usage = ResourceUsage.Default,
                                          ArraySize = 1,
                                      };

        for (var i = 0; i < LinkedTextureCount; i++)
        {
            var native = new SharpDX.Direct3D11.Texture2D(spoutDevice, nativeDescription);
            using var dxgiResource = native.QueryInterface<SharpDX.DXGI.Resource>();
            var imported = ResourceManager.Device.AdoptSharedTexture(dxgiResource.SharedHandle, importedDescription);

            if (imported == null)
            {
                native.Dispose();
                DisposeLinkedTextures();
                _lastError = $"Can't share a {width}x{height} {format} texture with Spout. "
                             + $"Spout uses the GPU {GetAdapterName()}; TiXL may be rendering on another one.";
                Log.Warning(_lastError);
                return false;
            }

            _linkedTextures.Add(new LinkedTexture(native, imported, ID3D11Texture2D.__CreateInstance(native.NativePointer)));
        }

        return true;
    }

    private void DisposeLinkedTextures()
    {
        foreach (var linked in _linkedTextures)
        {
            linked.SpoutTexture.Dispose();
            linked.Imported.Dispose();
            linked.Native.Dispose();
        }

        _linkedTextures.Clear();
        _linkedIndex = 0;
        _linkedWriteCount = 0;
    }

    private bool Initialize(string senderName, uint width, uint height)
    {
        if (!_initialized)
        {
            // create OpenGL context and make this become the primary context
            _deviceContext = DeviceContext.Create();
            _glContext = DeviceContext.GetCurrentContext();
            if (_glContext == IntPtr.Zero)
            {
                _glContext = _deviceContext.CreateContext(IntPtr.Zero);
                _deviceContext.MakeCurrent(_glContext);
            }

            // Without a Direct3D device of TiXL's to share, Spout creates its own.
            var nativeDevice = ResourceManager.Device.NativePointer;
            _device = nativeDevice != IntPtr.Zero ? ID3D11Device.__CreateInstance(nativeDevice) : null;
            _initialized = true;
        }
        else if (_glContext != DeviceContext.GetCurrentContext())
        {
            // Make this become the primary context
            if (_deviceContext == null || !_deviceContext.MakeCurrent(_glContext))
                return false;
        }

        // A size or name change needs a fresh sender.
        if (width != _width || height != _height || senderName != _openedName)
        {
            DisposeTextures();
            ReleaseSpout();
            _width = 0;
            _height = 0;
        }

        if (_spoutDX == null)
        {
            _spoutDX = new SpoutDX.SpoutDX();
            _spoutDX.OpenDirectX11(_device);
            Log.Debug($"Spout output is using adapter {GetAdapterName()}");

            // Create the sender and read back the name Spout chose (unique among senders of the same name).
            _spoutDX.SenderName = senderName;
            _openedName = senderName;
            _senderName = _spoutDX.SenderName;
            _width = width;
            _height = height;
        }

        return true;
    }

    private void ReleaseSpout()
    {
        if (_spoutDX == null)
            return;

        // They live on the device Spout is about to close.
        DisposeLinkedTextures();
        _spoutDX.ReleaseSender();
        _spoutDX.CloseDirectX11();
        _spoutDX.Dispose();
        _spoutDX = null;
    }

    private string GetAdapterName()
    {
        var adapterName = Marshal.AllocHGlobal(1024);
        string adapter;
        unsafe
        {
            var name = (sbyte*)adapterName;
            _spoutDX.GetAdapterName(_spoutDX.Adapter, name, 1024);
            adapter = new string(name);
        }

        Marshal.FreeHGlobal(adapterName);
        return adapter;
    }

    private void DisposeTextures()
    {
        foreach (var image in _sharedImages)
            image.Dispose();

        _sharedImages.Clear();
        DisposeLinkedTextures();
    }

    private const int NumTextureEntries = 2;

    /** One being written, one whose write may still be in flight, one finished for Spout to read. */
    private const int LinkedTextureCount = 3;

    private static int _instanceCount;
    private static bool _initialized;
    private static DeviceContext _deviceContext;
    private static IntPtr _glContext;
    private static ID3D11Device _device;

    private SpoutDX.SpoutDX _spoutDX;
    private string _requestedName;
    private string _openedName;
    private string _senderName;
    private string _lastError = string.Empty;
    private uint _width;
    private uint _height;
    private ID3D11Texture2D _texture;
    private bool _conversionWarning;
    private Format _previousFormat = Format.Unknown;
    private readonly TextureBgraReadAccess _textureConverter = new(targetFormat: Format.R16G16B16A16_Float);
    private readonly List<Texture2D> _sharedImages = new(NumTextureEntries);
    private int _currentIndex;
    private readonly List<LinkedTexture> _linkedTextures = new(LinkedTextureCount);
    private int _linkedIndex;
    private int _linkedWriteCount;
}
