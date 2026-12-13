using T3.Graphics.Compat;
using T3.Graphics;
using SpoutDX;
using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using T3.Core.DataTypes;
using T3.Core.Logging;
using T3.Core.Operator;
using T3.Core.Operator.Attributes;
using T3.Core.Operator.Slots;
using T3.Core.Resource;
using DeviceContext = OpenGL.DeviceContext;
using Resource = SharpDX.DXGI.Resource;
using DXTexture2D = T3.Graphics.Compat.Texture2D;

namespace Lib.io.video;

[Guid("25307357-6f6c-45b1-a38d-de635510a845")]
public class SpoutInput : Instance<SpoutInput>
{
    [Output(Guid = "10955469-F5C0-476D-8A1B-9CB2803820A9", DirtyFlagTrigger = DirtyFlagTrigger.Animated)]
    public readonly Slot<Texture2D> Texture = new();

    [Output(Guid = "B1662AE3-76C2-450D-B4A2-101EE410762B", DirtyFlagTrigger = DirtyFlagTrigger.Animated)]
    public readonly Slot<int> UpdateCount = new();

    public SpoutInput()
    {
        Texture.UpdateAction = Update;
        UpdateCount.UpdateAction = Update;
        _instance++;
    }

    private void Update(EvaluationContext context)
    {
        Command.GetValue(context);
        var receiverName = ReceiverName.GetValue(context);

        if (!ReceiveTexture(receiverName))
            Texture.Value = null;

        // ReceiverName.Update(context);
    }

    private string GetAdapterName(int adapterIndex)
    {
        IntPtr adapterName = Marshal.AllocHGlobal(1024);
        string adapter;
        unsafe
        {
            sbyte* name = (sbyte*)adapterName;
            _spoutDX.GetAdapterName(adapterIndex, name, 1024);
            adapter = new string(name);
        }

        Marshal.FreeHGlobal(adapterName);
        return adapter;
    }

    private string GetSenderAdapter()
    {
        IntPtr adapterName = Marshal.AllocHGlobal(1024);
        string adapter;
        unsafe
        {
            sbyte* name = (sbyte*)adapterName;
            _spoutDX.GetSenderAdapter(_receiverName, name, 1024);
            adapter = new string(name);
        }

        Marshal.FreeHGlobal(adapterName);
        return adapter;
    }

    private unsafe bool GetSenderInfo(ref uint width, ref uint height, ref IntPtr dxSharedHandle, ref uint dwFormat)
    {
        fixed (IntPtr* handle = &dxSharedHandle)
            return _spoutDX.GetSenderInfo(_receiverName, ref width, ref height, handle, ref dwFormat);
    }

    /// <summary>
    /// Opens a texture another process shared. Sharing is a D3D11 COM feature the facade does not wrap, so
    /// this goes through the native device — and stays Windows-only, as Spout itself is.
    /// </summary>
    private static DXTexture2D CreateD3D11Texture2D(DXTexture2D d3d11Texture2D)
    {
        var nativeDevice = ResourceManager.Device.NativePointer;

        if (nativeDevice == IntPtr.Zero || d3d11Texture2D.NativePointer == IntPtr.Zero)
            return null;

        using var nativeTexture = new SharpDX.Direct3D11.Texture2D(d3d11Texture2D.NativePointer);
        using var resource = nativeTexture.QueryInterface<Resource>();
        Marshal.AddRef(d3d11Texture2D.NativePointer);

        using var device = new SharpDX.Direct3D11.Device(nativeDevice);
        Marshal.AddRef(nativeDevice);
        using var shared = device.OpenSharedResource<SharpDX.Direct3D11.Texture2D>(resource.SharedHandle);

        return ResourceManager.Device.AdoptTexture(shared.NativePointer, d3d11Texture2D.Description);
    }

    private bool InitializeSpout(string receiverName, bool useWidthAndHeight, uint width, uint height)
    {
        // TODO: combine OpenGL context creation of Spout input and output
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

        // get rid of old textures?
        if ((useWidthAndHeight && (width != _width || height != _height))
            || receiverName != _receiverName)
        {
            DisposeTextures();
        }

        // create new spoutDX object
        if (_spoutDX == null)
        {
            _spoutDX = new SpoutDX.SpoutDX();
            _spoutDX.AdapterAuto = true;
            _spoutDX.OpenDirectX11(_device);

            // set new receiver
            _spoutDX.SetReceiverName(receiverName);
            //_spoutDX.CheckSenderFormat(receiverName);
            _receiverName = receiverName;
            ReceiverName.SetTypedInputValue(_receiverName);
        }
        else if (receiverName != _receiverName || !_spoutDX.IsConnected)
        {
            // set new receiver
            _spoutDX.SetReceiverName(receiverName);
            //_spoutDX.CheckSenderFormat(receiverName);
            _receiverName = receiverName;
            ReceiverName.SetTypedInputValue(_receiverName);
        }

        // switch to sender adapter if connected and adapter is not automatically chosen
        if (!_adapterSet && _spoutDX != null && _spoutDX.IsConnected && !_spoutDX.AdapterAuto)
        {
            string adapterName = GetSenderAdapter();
            for (var i = 0; i < _spoutDX.NumAdapters; i++)
            {
                if (GetAdapterName(i) == adapterName)
                {
                    if (_spoutDX.Adapter != i)
                    {
                        _spoutDX.SetAdapter(i);
                        Console.WriteLine(@$"Spout input switched to sender adapter");
                        break;
                    }
                }
            }

            Console.WriteLine(@$"Spout input is using adapter {GetAdapterName(_spoutDX.Adapter)}");
            _adapterSet = true;
        }

        return true;
    }

    private bool ReceiveTexture(string receiverName)
    {
        uint width = 0;
        uint height = 0;
        try
        {
            // initialize spout to get width and height
            if (!InitializeSpout(receiverName, false, 0, 0))
                return false;

            // re-initialize with correct receiver width and height
            if (_spoutDX != null)
            {
                _spoutDX.ReceiveTexture();
                width = _spoutDX.SenderWidth;
                height = _spoutDX.SenderHeight;
                if (width == 0 || height == 0)
                    return false;

                if (!InitializeSpout(receiverName, true, width, height))
                    return false;
            }
        }
        catch (Exception e)
        {
            Log.Debug("Initialization of Spout failed. Are Spout.dll and SpoutDX.dll present in the executable folder?", this);
            Log.Debug(e.ToString());
            _spoutDX?.ReleaseReceiver();
            _spoutDX?.CloseDirectX11();
            _spoutDX?.Dispose();
            _spoutDX = null;
            return false;
        }

        var device = ResourceManager.Device;
        try
        {
            if (!_spoutDX.IsFrameNew)
                return true;

            var sharesDeviceWithSpout = device.NativePointer != IntPtr.Zero;
            var readTexture = sharesDeviceWithSpout ? AdoptSenderTexture() : ImportSenderTexture();

            if (readTexture == null)
                return false;

            // check the input format
            uint senderWidth = 0;
            uint senderHeight = 0;
            IntPtr senderHandle = IntPtr.Zero;
            uint directXFormat = 0;

            // default to RGBA input
            Format textureFormat = Format.R8G8B8A8_UNorm;
            // check the currently received format
            if (GetSenderInfo(ref senderWidth, ref senderHeight, ref senderHandle, ref directXFormat))
            {
                // if a format is provided, use that,
                // otherwise use the format provided in the image that was received
                if (directXFormat != 0)
                    textureFormat = (Format)directXFormat;
                else
                    textureFormat = readTexture.Description.Format;
            }

            // The copy below needs matching formats, and the import already settled which one that is.
            if (!sharesDeviceWithSpout)
                textureFormat = readTexture.Description.Format;

            // create several textures with a given format with CPU access
            // to be able to read out the initial texture values
            if (sharedImage != null
                && ( sharedImage.Description.Format != textureFormat
                || sharedImage.Description.Width != (int)width
                || sharedImage.Description.Height != (int)height
                || sharedImage.Description.MipLevels != 1))
            {
                DisposeTextures();

                Log.Debug($"Spout input wxh = {senderWidth}x{senderHeight}, " +
                          $"handle = {senderHandle}, " +
                          $"format = {textureFormat} ({directXFormat})");
            }

            if ( sharedImage== null)
            {
                var imageDesc = new Texture2DDescription
                {
                    BindFlags = BindFlags.ShaderResource | BindFlags.RenderTarget,
                    Format = textureFormat,
                    Width = (int)width,
                    Height = (int)height,
                    MipLevels = 1,
                    SampleDescription = new SampleDescription(1, 0),
                    Usage = ResourceUsage.Default,
                    OptionFlags = ResourceOptionFlags.None,
                    CpuAccessFlags = CpuAccessFlags.None,
                    ArraySize = 1
                };

                sharedImage = new Texture2D(new DXTexture2D(device, imageDesc));

                _width = width;
                _height = height;
            }

            // sanity check
            if (_spoutDX == null || width == 0 || height == 0 || _width != width || _height != height)
                return false;

            // copy the spout texture to an internal image
            var immediateContext = device.ImmediateContext;
            immediateContext.CopyResource(readTexture, sharedImage);

            Texture.Value = sharedImage;
            UpdateCount.Value++;
        }
        catch (Exception e)
        {
            Log.Debug("Spout input texture reception failed: " + e.ToString());
        }

        return true;
    }

    /// <summary>The sender's texture as Spout opened it on TiXL's own Direct3D device.</summary>
    private DXTexture2D AdoptSenderTexture()
    {
        // The wrapper releases on dispose without having taken a reference, so one is added for it.
        using var senderTexture = new SharpDX.Direct3D11.Texture2D(_spoutDX.SenderTexture.__Instance);
        var description = senderTexture.Description;
        var adopted = ResourceManager.Device.AdoptTexture(senderTexture.NativePointer,
                                                          new T3.Graphics.Compat.Texture2DDescription
                                                              {
                                                                  Width = description.Width,
                                                                  Height = description.Height,
                                                                  MipLevels = description.MipLevels,
                                                                  ArraySize = description.ArraySize,
                                                                  Format = (T3.Graphics.Format)description.Format,
                                                                  SampleDescription = new SampleDescription(description.SampleDescription.Count,
                                                                                                            description.SampleDescription.Quality),
                                                                  BindFlags = (T3.Graphics.Compat.BindFlags)description.BindFlags,
                                                                  Usage = (T3.Graphics.Compat.ResourceUsage)description.Usage,
                                                              });

        Marshal.AddRef(senderTexture.NativePointer);
        return adopted;
    }

    /// <summary>
    /// The sender's texture imported by its share handle, for a backend Spout cannot share a device with.
    /// Kept until the sender replaces it: an import costs far more than the copy it feeds.
    /// </summary>
    private DXTexture2D ImportSenderTexture()
    {
        uint width = 0;
        uint height = 0;
        var handle = IntPtr.Zero;
        uint directXFormat = 0;

        if (!GetSenderInfo(ref width, ref height, ref handle, ref directXFormat) || handle == IntPtr.Zero)
            return null;

        if (handle == _importedHandle && width == _importedWidth && height == _importedHeight)
            return _importedTexture;

        _importedTexture?.Dispose();
        _importedHandle = handle;
        _importedWidth = width;
        _importedHeight = height;

        // Senders older than Direct3D 11 sharing report 0 or a Direct3D 9 format; all of those are BGRA.
        var format = directXFormat is 0 or D3D9FormatA8R8G8B8 or D3D9FormatX8R8G8B8 ? Format.B8G8R8A8_UNorm : (Format)directXFormat;

        _importedTexture = ResourceManager.Device.AdoptSharedTexture(handle,
                                                                     new Texture2DDescription
                                                                         {
                                                                             BindFlags = BindFlags.ShaderResource | BindFlags.RenderTarget,
                                                                             Format = format,
                                                                             Width = (int)width,
                                                                             Height = (int)height,
                                                                             MipLevels = 1,
                                                                             SampleDescription = new SampleDescription(1, 0),
                                                                             Usage = ResourceUsage.Default,
                                                                             ArraySize = 1,
                                                                         });

        if (_importedTexture == null)
        {
            Log.Warning($"Can't open the texture of Spout sender '{_receiverName}' ({width}x{height} {format}). "
                        + "The sender may be rendering on a different GPU.", this);
        }

        return _importedTexture;
    }

    protected void DisposeTextures()
    {
        sharedImage?.Dispose();
        sharedImage = null;

        _importedTexture?.Dispose();
        _importedTexture = null;
        _importedHandle = IntPtr.Zero;
    }

    #region IDisposable Support
    protected override void Dispose(bool isDisposing)
    {
        if (!isDisposing)
            return;
        
        // dispose textures
        DisposeTextures();

        _spoutDX?.ReleaseSender();
        _spoutDX?.CloseDirectX11();
        _spoutDX?.Dispose();
        _adapterSet = false;

        if (_instance > 0)
            --_instance;

        if (_instance <= 0)
        {
            _device?.Dispose();
            _deviceContext?.MakeCurrent(IntPtr.Zero);
            _deviceContext?.Dispose();
            _initialized = false;
        }
    }
    #endregion

    private static int _instance; // number of instances of this object
    private static bool _initialized; // were static members initialized?
    private static DeviceContext _deviceContext; // OpenGL device context
    private static IntPtr _glContext; // OpenGL context
    private static ID3D11Device _device; // Direct3D11 device

    private SpoutDX.SpoutDX _spoutDX; // spout object supporting DirectX
    private static bool _adapterSet; // was adapter set to sender's adapter?
    private string _receiverName; // name of our spout receiver
    private uint _width; // current width of our receiver
    private uint _height; // current height of our receiver

    private Texture2D sharedImage;

    private const uint D3D9FormatA8R8G8B8 = 21;
    private const uint D3D9FormatX8R8G8B8 = 22;

    private DXTexture2D _importedTexture;
    private IntPtr _importedHandle;
    private uint _importedWidth;
    private uint _importedHeight;

    [Input(Guid = "F7A7A410-FB91-448C-A0FE-BA4278D82107")]
    public readonly InputSlot<Command> Command = new();

    [Input(Guid = "C5C487D2-3EC0-49E3-9EA5-0B1238E82233")]
    public readonly InputSlot<string> ReceiverName = new();
}