using System.Numerics;
using T3.Graphics;
using T3.Graphics.Compat;
using T3.Graphics.Vulkan;
using Xunit;
using Xunit.Abstractions;
using Buffer = T3.Graphics.Compat.Buffer;
using Format = T3.Graphics.Format;

namespace Core.Tests;

/// <summary>
/// Renders through the compatibility layer onto the Vulkan backend and reads the pixels back. This is the
/// only test that touches a GPU: it covers the path an image operator takes — upload a texture, bind it with
/// a sampler and a constant buffer, draw a full-screen triangle, copy the result to a staging texture and map
/// it — and it skips itself where no Vulkan device exists.
/// </summary>
/// <remarks>
/// The shaders are SPIR-V compiled from HLSL by Slang with the register shifts the backend expects
/// (s/b/t/u at 0/16/32/160, offset by <see cref="ShaderSlots.BaseOf"/> per stage). They are embedded so the
/// test needs no compiler.
/// </remarks>
[Collection("Vulkan")]
public class VulkanBackendTests(ITestOutputHelper output)
{
    [Fact]
    public void ATexturedTriangleRendersAndReadsBack()
    {
        using var backend = TryCreateBackend();

        if (backend == null)
            return;

        output.WriteLine($"GPU: {backend.AdapterName}");

        var device = new Device(backend);
        var context = device.ImmediateContext;

        // A uniform source texture, so nothing depends on filtering or on where the triangle samples.
        var sourcePixels = new byte[Size * Size * 4];

        for (var i = 0; i < sourcePixels.Length; i += 4)
        {
            sourcePixels[i] = 200;
            sourcePixels[i + 1] = 100;
            sourcePixels[i + 2] = 50;
            sourcePixels[i + 3] = 255;
        }

        using var source = new Texture2D(device, Describe(BindFlags.ShaderResource, ResourceUsage.Default), sourcePixels);
        using var sourceView = new ShaderResourceView(device, source);

        using var target = new Texture2D(device, Describe(BindFlags.RenderTarget | BindFlags.ShaderResource, ResourceUsage.Default));
        using var targetView = new RenderTargetView(device, target);

        // Half brightness, so a wrong constant buffer cannot pass as a correct one.
        var tint = new[] { 0.5f, 0.5f, 0.5f, 1f };
        using var constants = new Buffer(device,
                                         new BufferDescription
                                             {
                                                 SizeInBytes = 16,
                                                 BindFlags = BindFlags.ConstantBuffer,
                                                 Usage = ResourceUsage.Dynamic,
                                                 CpuAccessFlags = CpuAccessFlags.Write,
                                             },
                                         System.Runtime.InteropServices.MemoryMarshal.AsBytes<float>(tint));

        using var sampler = new SamplerState(device,
                                             new SamplerStateDescription
                                                 {
                                                     Filter = Filter.MinMagMipPoint,
                                                     AddressU = TextureAddressMode.Wrap,
                                                     AddressV = TextureAddressMode.Wrap,
                                                     AddressW = TextureAddressMode.Wrap,
                                                     MaximumLod = float.MaxValue,
                                                 });

        using var vertexShader = new T3.Graphics.Compat.VertexShader(device, backend.CreateShader(ShaderStage.Vertex, VertexSpirv, "main", [], "vs"));
        using var pixelShader = new T3.Graphics.Compat.PixelShader(device, backend.CreateShader(ShaderStage.Pixel, PixelSpirv, "main", PixelBindings,
                                                                                                "ps"));

        using var rasterizer = new RasterizerState(device,
                                                   new RasterizerStateDescription
                                                       {
                                                           FillMode = FillMode.Solid,
                                                           CullMode = CullMode.None,
                                                           IsDepthClipEnabled = true,
                                                       });

        using var depthStencil = new DepthStencilState(device, new DepthStencilStateDescription { IsDepthEnabled = false });

        device.BeginFrame();
        context.OutputMerger.SetTargets(targetView);
        context.OutputMerger.SetDepthStencilState(depthStencil);
        context.Rasterizer.State = rasterizer;
        context.Rasterizer.SetViewport(0, 0, Size, Size);
        context.ClearRenderTargetView(targetView, new Vector4(0, 0, 0, 1));
        context.VertexShader.Set(vertexShader);
        context.PixelShader.Set(pixelShader);
        context.PixelShader.SetShaderResource(0, sourceView);
        context.PixelShader.SetSampler(0, sampler);
        context.PixelShader.SetConstantBuffer(0, constants);
        context.Draw(3, 0);
        device.EndFrame();

        using var staging = new Texture2D(device, Describe(BindFlags.None, ResourceUsage.Staging, CpuAccessFlags.Read));

        device.BeginFrame();
        context.CopyResource(target, staging);
        var box = context.MapSubresource(staging, 0, MapMode.Read, MapFlags.None);
        Assert.NotEqual(IntPtr.Zero, box.DataPointer);

        var pixels = new byte[Size * Size * 4];
        System.Runtime.InteropServices.Marshal.Copy(box.DataPointer, pixels, 0, pixels.Length);
        context.UnmapSubresource(staging, 0);

        output.WriteLine($"first pixel: {pixels[0]}, {pixels[1]}, {pixels[2]}, {pixels[3]}");

        // The source texture times the tint, within what 8-bit rounding allows.
        for (var i = 0; i < pixels.Length; i += 4)
        {
            Assert.InRange(pixels[i], 95, 105);
            Assert.InRange(pixels[i + 1], 45, 55);
            Assert.InRange(pixels[i + 2], 20, 30);
            Assert.Equal(255, pixels[i + 3]);
        }

        AssertValidationStayedQuiet();
    }

    [Fact]
    public void AnUnboundSlotDoesNotCrashTheDraw()
    {
        using var backend = TryCreateBackend();

        if (backend == null)
            return;

        var device = new Device(backend);
        var context = device.ImmediateContext;

        using var target = new Texture2D(device, Describe(BindFlags.RenderTarget, ResourceUsage.Default));
        using var targetView = new RenderTargetView(device, target);
        using var depthStencil = new DepthStencilState(device, new DepthStencilStateDescription { IsDepthEnabled = false });
        using var rasterizer = new RasterizerState(device, new RasterizerStateDescription { CullMode = CullMode.None, IsDepthClipEnabled = true });

        using var vertexShader = new T3.Graphics.Compat.VertexShader(device, backend.CreateShader(ShaderStage.Vertex, VertexSpirv, "main", [], "vs"));
        using var pixelShader = new T3.Graphics.Compat.PixelShader(device, backend.CreateShader(ShaderStage.Pixel, PixelSpirv, "main", PixelBindings,
                                                                                                "ps"));

        // The shader declares a texture, a sampler and a constant buffer, and this draw binds none of them.
        // Under D3D11 that read zeros instead of crashing, and operators depend on it.
        device.BeginFrame();
        context.OutputMerger.SetTargets(targetView);
        context.OutputMerger.SetDepthStencilState(depthStencil);
        context.Rasterizer.State = rasterizer;
        context.Rasterizer.SetViewport(0, 0, Size, Size);
        context.VertexShader.Set(vertexShader);
        context.PixelShader.Set(pixelShader);
        context.Draw(3, 0);
        device.EndFrame();

        using var staging = new Texture2D(device, Describe(BindFlags.None, ResourceUsage.Staging, CpuAccessFlags.Read));

        device.BeginFrame();
        context.CopyResource(target, staging);
        var box = context.MapSubresource(staging, 0, MapMode.Read, MapFlags.None);
        context.UnmapSubresource(staging, 0);

        Assert.NotEqual(IntPtr.Zero, box.DataPointer);
        AssertValidationStayedQuiet();
    }

    [Fact]
    public void ThePipelineCacheReturnsTheSamePipelineForTheSameState()
    {
        using var backend = TryCreateBackend();

        if (backend == null)
            return;

        using var vertexShader = backend.CreateShader(ShaderStage.Vertex, VertexSpirv, "main", [], "vs");
        using var pixelShader = backend.CreateShader(ShaderStage.Pixel, PixelSpirv, "main", PixelBindings, "ps");

        var description = new GraphicsPipelineDescription
                              {
                                  VertexShader = vertexShader,
                                  PixelShader = pixelShader,
                                  Topology = Topology.TriangleList,
                                  RenderTargetCount = 1,
                                  Samples = new SampleDescription(1, 0),
                              };

        var formats = new FormatSet();
        formats[0] = Format.R8G8B8A8_UNorm;
        description = description with { RenderTargetFormats = formats };

        Assert.Same(backend.GetOrCreatePipeline(description), backend.GetOrCreatePipeline(description));

        // A blend state on a target the first pipeline did not blend has to produce a different pipeline —
        // the inline arrays in the description are why its equality is written out by hand.
        var blend = new BlendTargetStates();
        blend[0] = new BlendTargetState { Enabled = true, WriteMask = ColorComponents.All };
        var blended = description with { Blend = blend };

        Assert.NotSame(backend.GetOrCreatePipeline(description), backend.GetOrCreatePipeline(blended));
        AssertValidationStayedQuiet();
    }

    /// <summary>
    /// How image loading builds a mipped texture: every level points at the one buffer that holds level 0,
    /// because the coarser levels are filtered down on the GPU straight after. A DataRectangle carries only a
    /// row pitch, so the compatibility layer has to work out how many bytes each level covers — taking the
    /// row pitch for it stages a single row and the copy then reads past the staging buffer, which faults the
    /// GPU rather than failing cleanly.
    /// </summary>
    [Fact]
    public void AMippedTextureUploadsEveryLevelFromOneBuffer()
    {
        using var backend = TryCreateBackend();

        if (backend == null)
            return;

        var device = new Device(backend);

        const int width = 64;
        const int height = 64;
        var mipLevels = (int)Math.Log(width, 2.0) + 1;

        var pixels = new byte[width * height * 4];
        for (var i = 0; i < pixels.Length; i++)
        {
            pixels[i] = (byte)i;
        }

        var pinned = System.Runtime.InteropServices.GCHandle.Alloc(pixels, System.Runtime.InteropServices.GCHandleType.Pinned);

        try
        {
            var data = pinned.AddrOfPinnedObject();
            var stride = width * 4;
            var rectangles = new DataRectangle[mipLevels];

            for (var i = 0; i < mipLevels; i++)
            {
                rectangles[i] = new DataRectangle(data, stride);
                stride /= 2;
            }

            var description = Describe(BindFlags.ShaderResource, ResourceUsage.Default) with
                                  {
                                      Width = width,
                                      Height = height,
                                      MipLevels = mipLevels,
                                  };

            using var texture = new Texture2D(device, description, rectangles);
            Assert.Equal(mipLevels, texture.Description.MipLevels);
        }
        finally
        {
            pinned.Free();
        }

        AssertValidationStayedQuiet();
    }

    /// <summary>
    /// A multisampled render target, the way the RenderTarget operator asks for one. Vulkan only accepts a
    /// sample count the device reports for that format and usage, so a graph asking for more has to be given
    /// what the device has rather than an image that fails to create.
    /// </summary>
    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    [InlineData(4)]
    [InlineData(8)]
    [InlineData(16)]
    [InlineData(32)]
    public void AMultisampledRenderTargetIsCreatedAtASupportedSampleCount(int sampleCount)
    {
        using var backend = TryCreateBackend();

        if (backend == null)
            return;

        var device = new Device(backend);

        var description = new Texture2DDescription
                              {
                                  Width = 256,
                                  Height = 256,
                                  ArraySize = 1,
                                  MipLevels = 1,
                                  Format = Format.R16G16B16A16_Float,
                                  BindFlags = BindFlags.RenderTarget | BindFlags.ShaderResource,
                                  Usage = ResourceUsage.Default,
                                  CpuAccessFlags = CpuAccessFlags.None,
                                  SampleDescription = new SampleDescription(sampleCount, 0),
                              };

        using var texture = new Texture2D(device, description);
        Assert.NotNull(texture.Native);

        // The views are where a texture that failed to create turns into a null reference far away.
        using var srv = new ShaderResourceView(device, texture);
        using var rtv = new RenderTargetView(device, texture,
                                             new RenderTargetViewDescription
                                                 {
                                                     Format = description.Format,
                                                     Dimension = sampleCount > 1
                                                                     ? RenderTargetViewDimension.Texture2DMultisampled
                                                                     : RenderTargetViewDimension.Texture2D,
                                                 });

        Assert.NotNull(srv.Native);
        Assert.NotNull(rtv.Native);
        output.WriteLine($"{sampleCount}x created with views");

        AssertValidationStayedQuiet();
    }

    /// <summary>
    /// Exactly what loading an image does: a non-square, non-power-of-two texture whose levels all alias the
    /// one buffer holding level 0, then mips generated on the GPU from it.
    /// </summary>
    [Fact]
    public void AnImageSizedTextureGeneratesItsMips()
    {
        using var backend = TryCreateBackend();

        if (backend == null)
            return;

        var device = new Device(backend);
        var context = device.ImmediateContext;

        const int width = 640;
        const int height = 360;
        var mipLevels = (int)Math.Log(width, 2.0) + 1;
        output.WriteLine($"{width}x{height}, {mipLevels} mip levels");

        var pixels = new byte[width * height * 4];
        for (var i = 0; i < pixels.Length; i++)
        {
            pixels[i] = (byte)i;
        }

        var pinned = System.Runtime.InteropServices.GCHandle.Alloc(pixels, System.Runtime.InteropServices.GCHandleType.Pinned);

        try
        {
            var stride = width * 4;
            var rectangles = new DataRectangle[mipLevels];

            for (var i = 0; i < mipLevels; i++)
            {
                rectangles[i] = new DataRectangle(pinned.AddrOfPinnedObject(), stride);
                stride /= 2;
            }

            var description = new Texture2DDescription
                                  {
                                      Width = width,
                                      Height = height,
                                      ArraySize = 1,
                                      MipLevels = mipLevels,
                                      Format = Format.R8G8B8A8_UNorm,
                                      BindFlags = BindFlags.ShaderResource | BindFlags.RenderTarget,
                                      Usage = ResourceUsage.Default,
                                      CpuAccessFlags = CpuAccessFlags.None,
                                      OptionFlags = ResourceOptionFlags.GenerateMipMaps,
                                      SampleDescription = new SampleDescription(1, 0),
                                  };

            using var texture = new Texture2D(device, description, rectangles);
            using var view = new ShaderResourceView(device, texture);

            device.BeginFrame();
            context.GenerateMips(view);
            device.EndFrame();
        }
        finally
        {
            pinned.Free();
        }

        AssertValidationStayedQuiet();
    }

    /// <summary>
    /// D3D11 ignores the pitches when the target is a buffer, so callers pass zero for both and expect the
    /// whole buffer to be written. Deriving the byte count from those pitches uploads nothing at all, which
    /// no validation layer complains about — the constants are simply never there.
    /// </summary>
    [Fact]
    public void AConstantBufferUpdatedWithoutPitchesReceivesItsData()
    {
        using var backend = TryCreateBackend();

        if (backend == null)
            return;

        var device = new Device(backend);
        var context = device.ImmediateContext;

        var values = new float[] { 1, 2, 3, 4 };
        var bytes = System.Runtime.InteropServices.MemoryMarshal.AsBytes<float>(values);

        using var constants = new Buffer(device,
                                         new BufferDescription
                                             {
                                                 SizeInBytes = bytes.Length,
                                                 BindFlags = BindFlags.ConstantBuffer,
                                                 Usage = ResourceUsage.Default,
                                             });

        using var staging = new Buffer(device,
                                       new BufferDescription
                                           {
                                               SizeInBytes = bytes.Length,
                                               BindFlags = BindFlags.None,
                                               Usage = ResourceUsage.Staging,
                                               CpuAccessFlags = CpuAccessFlags.Read,
                                           });

        var pinned = System.Runtime.InteropServices.GCHandle.Alloc(values, System.Runtime.InteropServices.GCHandleType.Pinned);

        try
        {
            device.BeginFrame();
            // Both pitches zero, the way PointLightStack and ResourceManager write their constants.
            context.UpdateSubresource(new DataBox(pinned.AddrOfPinnedObject(), 0, 0), constants);
            context.CopyResource(constants, staging);
            device.EndFrame();
        }
        finally
        {
            pinned.Free();
        }

        device.BeginFrame();
        var box = context.MapSubresource(staging, 0, MapMode.Read, MapFlags.None);
        Assert.NotEqual(IntPtr.Zero, box.DataPointer);

        var readBack = new float[values.Length];
        System.Runtime.InteropServices.Marshal.Copy(box.DataPointer, readBack, 0, readBack.Length);
        context.UnmapSubresource(staging, 0);

        Assert.Equal(values, readBack);
        AssertValidationStayedQuiet();
    }

    /// <summary>
    /// A 2D upload that declares only a row pitch still covers every row of the subresource. Treating the
    /// zero slice pitch as the byte count stages one row, and the copy then reads past the staging buffer —
    /// the fault the camera and video operators would hit on their first frame.
    /// </summary>
    [Fact]
    public void A2DUploadWithoutASlicePitchCoversEveryRow()
    {
        using var backend = TryCreateBackend();

        if (backend == null)
            return;

        var device = new Device(backend);
        var context = device.ImmediateContext;

        var pixels = new byte[Size * Size * 4];
        for (var i = 0; i < pixels.Length; i++)
        {
            pixels[i] = (byte)(i + 1);
        }

        using var texture = new Texture2D(device, Describe(BindFlags.ShaderResource, ResourceUsage.Default));
        using var staging = new Texture2D(device, Describe(BindFlags.None, ResourceUsage.Staging, CpuAccessFlags.Read));

        var pinned = System.Runtime.InteropServices.GCHandle.Alloc(pixels, System.Runtime.InteropServices.GCHandleType.Pinned);

        try
        {
            device.BeginFrame();
            // Row pitch only, the way the camera and video operators upload their frames.
            context.UpdateSubresource(new DataBox(pinned.AddrOfPinnedObject(), Size * 4, 0), texture);
            context.CopyResource(texture, staging);
            device.EndFrame();
        }
        finally
        {
            pinned.Free();
        }

        device.BeginFrame();
        var box = context.MapSubresource(staging, 0, MapMode.Read, MapFlags.None);
        Assert.NotEqual(IntPtr.Zero, box.DataPointer);

        var readBack = new byte[pixels.Length];
        System.Runtime.InteropServices.Marshal.Copy(box.DataPointer, readBack, 0, readBack.Length);
        context.UnmapSubresource(staging, 0);

        // The last row matters: staging only the first one leaves it at zero.
        Assert.Equal(pixels, readBack);
        AssertValidationStayedQuiet();
    }

    /// <summary>
    /// A texture created with initial data that declares only a row pitch, as the editor's font atlas is. D3D11
    /// ignores a 2D texture's slice pitch, so callers leave it 0, and the whole image still has to arrive.
    /// </summary>
    [Fact]
    public void ATextureCreatedWithoutASlicePitchReceivesEveryRow()
    {
        using var backend = TryCreateBackend();

        if (backend == null)
            return;

        var device = new Device(backend);
        var context = device.ImmediateContext;

        var pixels = new byte[Size * Size * 4];
        for (var i = 0; i < pixels.Length; i++)
        {
            pixels[i] = (byte)(i + 1);
        }

        var pinned = System.Runtime.InteropServices.GCHandle.Alloc(pixels, System.Runtime.InteropServices.GCHandleType.Pinned);

        try
        {
            using var texture = new Texture2D(device, Describe(BindFlags.ShaderResource, ResourceUsage.Default),
                                              [new DataBox(pinned.AddrOfPinnedObject(), Size * 4, 0)]);
            using var staging = new Texture2D(device, Describe(BindFlags.None, ResourceUsage.Staging, CpuAccessFlags.Read));

            device.BeginFrame();
            context.CopyResource(texture, staging);
            device.EndFrame();

            device.BeginFrame();
            var box = context.MapSubresource(staging, 0, MapMode.Read, MapFlags.None);
            Assert.NotEqual(IntPtr.Zero, box.DataPointer);

            var readBack = new byte[pixels.Length];
            System.Runtime.InteropServices.Marshal.Copy(box.DataPointer, readBack, 0, readBack.Length);
            context.UnmapSubresource(staging, 0);
            device.EndFrame();

            Assert.Equal(pixels, readBack);
        }
        finally
        {
            pinned.Free();
        }

        AssertValidationStayedQuiet();
    }

    /// <summary>
    /// Copying between a texture and a staging texture with smaller pixels. D3D11 ignores the mismatch; on Vulkan
    /// it would run past the staging buffer and lose the device.
    /// </summary>
    [Fact]
    public void ACopyThatExceedsTheStagingTextureIsSkipped()
    {
        using var backend = TryCreateBackend();

        if (backend == null)
            return;

        var device = new Device(backend);
        var context = device.ImmediateContext;

        var floatDescription = Describe(BindFlags.ShaderResource | BindFlags.RenderTarget, ResourceUsage.Default);
        floatDescription.Format = Format.R16G16B16A16_Float;

        using var texture = new Texture2D(device, floatDescription);
        using var staging = new Texture2D(device, Describe(BindFlags.None, ResourceUsage.Staging, CpuAccessFlags.Read));

        device.BeginFrame();
        context.CopyResource(texture, staging);
        context.CopyResource(staging, texture);
        context.CopySubresourceRegion(staging, 0, null, texture, 0);
        device.EndFrame();

        AssertValidationStayedQuiet();
    }

    /// <summary>
    /// A texture uploaded mid-frame and sampled by a later draw of the same pass. The upload closes the pass, the
    /// next draw reopens it, and the draw after that finds the texture still in the transfer layout: its
    /// transition must not land inside the open pass, where Vulkan forbids layout changes.
    /// </summary>
    [Fact]
    public void ATextureUploadedMidPassIsTransitionedOutsideThePass()
    {
        using var backend = TryCreateBackend();

        if (backend == null)
            return;

        var device = new Device(backend);
        var context = device.ImmediateContext;

        using var first = new Texture2D(device, Describe(BindFlags.ShaderResource, ResourceUsage.Default), UniformPixels(200, 100, 50));
        using var firstView = new ShaderResourceView(device, first);
        using var second = new Texture2D(device, Describe(BindFlags.ShaderResource, ResourceUsage.Default));
        using var secondView = new ShaderResourceView(device, second);

        using var target = new Texture2D(device, Describe(BindFlags.RenderTarget | BindFlags.ShaderResource, ResourceUsage.Default));
        using var targetView = new RenderTargetView(device, target);

        var tint = new[] { 0.5f, 0.5f, 0.5f, 1f };
        using var constants = new Buffer(device,
                                         new BufferDescription
                                             {
                                                 SizeInBytes = 16,
                                                 BindFlags = BindFlags.ConstantBuffer,
                                                 Usage = ResourceUsage.Dynamic,
                                                 CpuAccessFlags = CpuAccessFlags.Write,
                                             },
                                         System.Runtime.InteropServices.MemoryMarshal.AsBytes<float>(tint));

        using var sampler = new SamplerState(device, new SamplerStateDescription { Filter = Filter.MinMagMipPoint, MaximumLod = float.MaxValue });
        using var vertexShader = new T3.Graphics.Compat.VertexShader(device, backend.CreateShader(ShaderStage.Vertex, VertexSpirv, "main", [], "vs"));
        using var pixelShader = new T3.Graphics.Compat.PixelShader(device, backend.CreateShader(ShaderStage.Pixel, PixelSpirv, "main", PixelBindings,
                                                                                                "ps"));
        using var rasterizer = new RasterizerState(device, new RasterizerStateDescription { FillMode = FillMode.Solid, CullMode = CullMode.None });
        using var depthStencil = new DepthStencilState(device, new DepthStencilStateDescription { IsDepthEnabled = false });

        var secondPixels = UniformPixels(100, 200, 40);
        var pinned = System.Runtime.InteropServices.GCHandle.Alloc(secondPixels, System.Runtime.InteropServices.GCHandleType.Pinned);

        try
        {
            device.BeginFrame();
            context.OutputMerger.SetTargets(targetView);
            context.OutputMerger.SetDepthStencilState(depthStencil);
            context.Rasterizer.State = rasterizer;
            context.Rasterizer.SetViewport(0, 0, Size, Size);
            context.ClearRenderTargetView(targetView, new Vector4(0, 0, 0, 1));
            context.VertexShader.Set(vertexShader);
            context.PixelShader.Set(pixelShader);
            context.PixelShader.SetSampler(0, sampler);
            context.PixelShader.SetConstantBuffer(0, constants);

            context.UpdateSubresource(new DataBox(pinned.AddrOfPinnedObject(), Size * 4, 0), second);

            context.PixelShader.SetShaderResource(0, firstView);
            context.Draw(3, 0);

            context.PixelShader.SetShaderResource(0, secondView);
            context.Draw(3, 0);
            device.EndFrame();
        }
        finally
        {
            pinned.Free();
        }

        using var staging = new Texture2D(device, Describe(BindFlags.None, ResourceUsage.Staging, CpuAccessFlags.Read));

        device.BeginFrame();
        context.CopyResource(target, staging);
        var box = context.MapSubresource(staging, 0, MapMode.Read, MapFlags.None);
        var pixels = new byte[Size * Size * 4];
        System.Runtime.InteropServices.Marshal.Copy(box.DataPointer, pixels, 0, pixels.Length);
        context.UnmapSubresource(staging, 0);
        device.EndFrame();

        // The second draw wins: the uploaded texture at half brightness.
        for (var i = 0; i < pixels.Length; i += 4)
        {
            Assert.InRange(pixels[i], 45, 55);
            Assert.InRange(pixels[i + 1], 95, 105);
            Assert.InRange(pixels[i + 2], 15, 25);
        }

        AssertValidationStayedQuiet();
    }

    /// <summary>
    /// A blocking read in the middle of a frame, as the screenshot readback does: the frame is submitted and
    /// waited for, and the draws after it still land. D3D11's flush lets the frame go on, and the caller keeps
    /// its targets and bindings without setting them again.
    /// </summary>
    [Fact]
    public void AFrameGoesOnAfterAMidFrameRead()
    {
        using var backend = TryCreateBackend();

        if (backend == null)
            return;

        var device = new Device(backend);
        var context = device.ImmediateContext;

        using var first = new Texture2D(device, Describe(BindFlags.ShaderResource, ResourceUsage.Default), UniformPixels(200, 100, 50));
        using var firstView = new ShaderResourceView(device, first);
        using var second = new Texture2D(device, Describe(BindFlags.ShaderResource, ResourceUsage.Default), UniformPixels(100, 200, 40));
        using var secondView = new ShaderResourceView(device, second);

        using var target = new Texture2D(device, Describe(BindFlags.RenderTarget | BindFlags.ShaderResource, ResourceUsage.Default));
        using var targetView = new RenderTargetView(device, target);
        using var staging = new Texture2D(device, Describe(BindFlags.None, ResourceUsage.Staging, CpuAccessFlags.Read));

        var tint = new[] { 0.5f, 0.5f, 0.5f, 1f };
        using var constants = new Buffer(device,
                                         new BufferDescription
                                             {
                                                 SizeInBytes = 16,
                                                 BindFlags = BindFlags.ConstantBuffer,
                                                 Usage = ResourceUsage.Dynamic,
                                                 CpuAccessFlags = CpuAccessFlags.Write,
                                             },
                                         System.Runtime.InteropServices.MemoryMarshal.AsBytes<float>(tint));

        using var sampler = new SamplerState(device, new SamplerStateDescription { Filter = Filter.MinMagMipPoint, MaximumLod = float.MaxValue });
        using var vertexShader = new T3.Graphics.Compat.VertexShader(device, backend.CreateShader(ShaderStage.Vertex, VertexSpirv, "main", [], "vs"));
        using var pixelShader = new T3.Graphics.Compat.PixelShader(device, backend.CreateShader(ShaderStage.Pixel, PixelSpirv, "main", PixelBindings,
                                                                                                "ps"));
        using var rasterizer = new RasterizerState(device, new RasterizerStateDescription { FillMode = FillMode.Solid, CullMode = CullMode.None });
        using var depthStencil = new DepthStencilState(device, new DepthStencilStateDescription { IsDepthEnabled = false });

        device.BeginFrame();
        context.OutputMerger.SetTargets(targetView);
        context.OutputMerger.SetDepthStencilState(depthStencil);
        context.Rasterizer.State = rasterizer;
        context.Rasterizer.SetViewport(0, 0, Size, Size);
        context.VertexShader.Set(vertexShader);
        context.PixelShader.Set(pixelShader);
        context.PixelShader.SetSampler(0, sampler);
        context.PixelShader.SetConstantBuffer(0, constants);
        context.PixelShader.SetShaderResource(0, firstView);
        context.Draw(3, 0);

        context.CopyResource(target, staging);
        var midFrame = ReadPixels(context, staging);

        // Same targets, shaders and sampler, set before the read: only the texture changes.
        context.PixelShader.SetShaderResource(0, secondView);
        context.Draw(3, 0);
        device.EndFrame();

        device.BeginFrame();
        context.CopyResource(target, staging);
        var endOfFrame = ReadPixels(context, staging);
        device.EndFrame();

        Assert.InRange(midFrame[0], 95, 105);
        Assert.InRange(endOfFrame[0], 45, 55);
        Assert.InRange(endOfFrame[1], 95, 105);
        AssertValidationStayedQuiet();
    }

    /// <summary>
    /// A clear is applied by the next pass that renders into the target. With no draw after it, the clear still has
    /// to reach the texture before anything reads it, even in a later frame.
    /// </summary>
    [Fact]
    public void AClearWithoutADrawReachesTheNextRead()
    {
        using var backend = TryCreateBackend();

        if (backend == null)
            return;

        var device = new Device(backend);
        var context = device.ImmediateContext;

        using var target = new Texture2D(device, Describe(BindFlags.RenderTarget | BindFlags.ShaderResource, ResourceUsage.Default));
        using var targetView = new RenderTargetView(device, target);
        using var staging = new Texture2D(device, Describe(BindFlags.None, ResourceUsage.Staging, CpuAccessFlags.Read));

        device.BeginFrame();
        context.ClearRenderTargetView(targetView, new Vector4(1, 0, 0, 1));
        device.EndFrame();

        device.BeginFrame();
        context.CopyResource(target, staging);
        var pixels = ReadPixels(context, staging);
        device.EndFrame();

        for (var i = 0; i < pixels.Length; i += 4)
        {
            Assert.Equal(255, pixels[i]);
            Assert.Equal(0, pixels[i + 1]);
            Assert.Equal(0, pixels[i + 2]);
        }

        AssertValidationStayedQuiet();
    }

    /// <summary>
    /// A clear between two draws to the same target: the first draw is wiped, and the second, covering only the left
    /// half, lands on the clear colour. The pass reopened after the clear clears on load.
    /// </summary>
    [Fact]
    public void AClearBetweenDrawsWipesTheFirstDraw()
    {
        using var backend = TryCreateBackend();

        if (backend == null)
            return;

        var device = new Device(backend);
        var context = device.ImmediateContext;

        using var source = new Texture2D(device, Describe(BindFlags.ShaderResource, ResourceUsage.Default), UniformPixels(200, 100, 50));
        using var sourceView = new ShaderResourceView(device, source);
        using var target = new Texture2D(device, Describe(BindFlags.RenderTarget | BindFlags.ShaderResource, ResourceUsage.Default));
        using var targetView = new RenderTargetView(device, target);
        using var staging = new Texture2D(device, Describe(BindFlags.None, ResourceUsage.Staging, CpuAccessFlags.Read));

        var tint = new[] { 0.5f, 0.5f, 0.5f, 1f };
        using var constants = new Buffer(device,
                                         new BufferDescription
                                             {
                                                 SizeInBytes = 16,
                                                 BindFlags = BindFlags.ConstantBuffer,
                                                 Usage = ResourceUsage.Dynamic,
                                                 CpuAccessFlags = CpuAccessFlags.Write,
                                             },
                                         System.Runtime.InteropServices.MemoryMarshal.AsBytes<float>(tint));

        using var sampler = new SamplerState(device, new SamplerStateDescription { Filter = Filter.MinMagMipPoint, MaximumLod = float.MaxValue });
        using var vertexShader = new T3.Graphics.Compat.VertexShader(device, backend.CreateShader(ShaderStage.Vertex, VertexSpirv, "main", [], "vs"));
        using var pixelShader = new T3.Graphics.Compat.PixelShader(device, backend.CreateShader(ShaderStage.Pixel, PixelSpirv, "main", PixelBindings,
                                                                                                "ps"));
        using var rasterizer = new RasterizerState(device, new RasterizerStateDescription { FillMode = FillMode.Solid, CullMode = CullMode.None });
        using var depthStencil = new DepthStencilState(device, new DepthStencilStateDescription { IsDepthEnabled = false });

        device.BeginFrame();
        context.OutputMerger.SetTargets(targetView);
        context.OutputMerger.SetDepthStencilState(depthStencil);
        context.Rasterizer.State = rasterizer;
        context.Rasterizer.SetViewport(0, 0, Size, Size);
        context.ClearRenderTargetView(targetView, new Vector4(0, 0, 1, 1));
        context.VertexShader.Set(vertexShader);
        context.PixelShader.Set(pixelShader);
        context.PixelShader.SetShaderResource(0, sourceView);
        context.PixelShader.SetSampler(0, sampler);
        context.PixelShader.SetConstantBuffer(0, constants);
        context.Draw(3, 0);

        context.ClearRenderTargetView(targetView, new Vector4(0, 1, 0, 1));
        context.Rasterizer.SetViewport(0, 0, Size / 2, Size);
        context.Draw(3, 0);
        device.EndFrame();

        device.BeginFrame();
        context.CopyResource(target, staging);
        var pixels = ReadPixels(context, staging);
        device.EndFrame();

        for (var y = 0; y < Size; y++)
        {
            for (var x = 0; x < Size; x++)
            {
                var i = (y * Size + x) * 4;

                if (x < Size / 2)
                {
                    Assert.InRange(pixels[i], 95, 105);
                    Assert.InRange(pixels[i + 1], 45, 55);
                }
                else
                {
                    Assert.Equal(0, pixels[i]);
                    Assert.Equal(255, pixels[i + 1]);
                    Assert.Equal(0, pixels[i + 2]);
                }
            }
        }

        AssertValidationStayedQuiet();
    }

    private static byte[] ReadPixels(DeviceContext context, Texture2D staging)
    {
        var box = context.MapSubresource(staging, 0, MapMode.Read, MapFlags.None);
        var pixels = new byte[Size * Size * 4];
        System.Runtime.InteropServices.Marshal.Copy(box.DataPointer, pixels, 0, pixels.Length);
        context.UnmapSubresource(staging, 0);
        return pixels;
    }

    private static byte[] UniformPixels(byte red, byte green, byte blue)
    {
        var pixels = new byte[Size * Size * 4];
        for (var i = 0; i < pixels.Length; i += 4)
        {
            pixels[i] = red;
            pixels[i + 1] = green;
            pixels[i + 2] = blue;
            pixels[i + 3] = 255;
        }

        return pixels;
    }

    /// <summary>
    /// The path Spout takes: a Direct3D 11 device publishes a texture by share handle and Vulkan reads the
    /// same memory. Skips itself off Windows, and where the two APIs would pick different GPUs.
    /// </summary>
    [Fact]
    public async Task ATextureSharedByDirect3DIsImportedWithItsPixels()
    {
        if (!OperatingSystem.IsWindows())
            return;

        using var backend = TryCreateBackend();

        if (backend == null)
            return;

        using var d3dDevice = TryCreateDirect3DDeviceOnTheSameGpu(backend);

        if (d3dDevice == null)
            return;

        // BGRA, Spout's default format.
        var pixels = new byte[Size * Size * 4];

        for (var i = 0; i < pixels.Length; i += 4)
        {
            pixels[i] = 30;
            pixels[i + 1] = 120;
            pixels[i + 2] = 210;
            pixels[i + 3] = 255;
        }

        var pinned = System.Runtime.InteropServices.GCHandle.Alloc(pixels, System.Runtime.InteropServices.GCHandleType.Pinned);

        try
        {
            using var shared = new SharpDX.Direct3D11.Texture2D(d3dDevice,
                                                                new SharpDX.Direct3D11.Texture2DDescription
                                                                    {
                                                                        Width = Size,
                                                                        Height = Size,
                                                                        MipLevels = 1,
                                                                        ArraySize = 1,
                                                                        Format = SharpDX.DXGI.Format.B8G8R8A8_UNorm,
                                                                        SampleDescription = new SharpDX.DXGI.SampleDescription(1, 0),
                                                                        Usage = SharpDX.Direct3D11.ResourceUsage.Default,
                                                                        BindFlags = SharpDX.Direct3D11.BindFlags.RenderTarget
                                                                                    | SharpDX.Direct3D11.BindFlags.ShaderResource,
                                                                        OptionFlags = SharpDX.Direct3D11.ResourceOptionFlags.Shared,
                                                                    },
                                                                new SharpDX.DataRectangle(pinned.AddrOfPinnedObject(), Size * 4));
            d3dDevice.ImmediateContext.Flush();

            using var dxgiResource = shared.QueryInterface<SharpDX.DXGI.Resource>();

            var description = new TextureDescription
                                  {
                                      Dimension = TextureDimension.Texture2D,
                                      Width = Size,
                                      Height = Size,
                                      ArraySize = 1,
                                      MipLevels = 1,
                                      Format = Format.B8G8R8A8_UNorm,
                                      Samples = new T3.Graphics.SampleDescription(1, 0),
                                      Usage = TextureUsage.Sampled | TextureUsage.RenderTarget,
                                  };

            using var imported = backend.AdoptSharedTexture(dxgiResource.SharedHandle, description, "shared");
            Assert.NotNull(imported);

            using var readback = await backend.ReadbackAsync(imported, 0, 0);
            Assert.Equal(pixels, readback.Data.ToArray());
        }
        finally
        {
            pinned.Free();
        }

        AssertValidationStayedQuiet();
    }

    /// <summary>
    /// The sending direction: what Vulkan copies into an imported texture is what Direct3D finds in it.
    /// </summary>
    [Fact]
    public void ATextureSharedByDirect3DReceivesWhatVulkanCopiesIntoIt()
    {
        if (!OperatingSystem.IsWindows())
            return;

        using var backend = TryCreateBackend();

        if (backend == null)
            return;

        using var d3dDevice = TryCreateDirect3DDeviceOnTheSameGpu(backend);

        if (d3dDevice == null)
            return;

        var sharedDescription = new SharpDX.Direct3D11.Texture2DDescription
                                    {
                                        Width = Size,
                                        Height = Size,
                                        MipLevels = 1,
                                        ArraySize = 1,
                                        Format = SharpDX.DXGI.Format.R8G8B8A8_UNorm,
                                        SampleDescription = new SharpDX.DXGI.SampleDescription(1, 0),
                                        Usage = SharpDX.Direct3D11.ResourceUsage.Default,
                                        BindFlags = SharpDX.Direct3D11.BindFlags.RenderTarget | SharpDX.Direct3D11.BindFlags.ShaderResource,
                                        OptionFlags = SharpDX.Direct3D11.ResourceOptionFlags.Shared,
                                    };

        using var shared = new SharpDX.Direct3D11.Texture2D(d3dDevice, sharedDescription);
        using var dxgiResource = shared.QueryInterface<SharpDX.DXGI.Resource>();

        var device = new Device(backend);
        var context = device.ImmediateContext;

        var pixels = new byte[Size * Size * 4];

        for (var i = 0; i < pixels.Length; i += 4)
        {
            pixels[i] = 210;
            pixels[i + 1] = 120;
            pixels[i + 2] = 30;
            pixels[i + 3] = 255;
        }

        using var source = new Texture2D(device, Describe(BindFlags.ShaderResource, ResourceUsage.Default), pixels);
        using var imported = device.AdoptSharedTexture(dxgiResource.SharedHandle,
                                                       Describe(BindFlags.RenderTarget | BindFlags.ShaderResource, ResourceUsage.Default));
        Assert.NotNull(imported);

        device.BeginFrame();
        context.CopyResource(source, imported);
        device.EndFrame();
        backend.FlushAndWait();

        var stagingDescription = sharedDescription;
        stagingDescription.Usage = SharpDX.Direct3D11.ResourceUsage.Staging;
        stagingDescription.BindFlags = SharpDX.Direct3D11.BindFlags.None;
        stagingDescription.OptionFlags = SharpDX.Direct3D11.ResourceOptionFlags.None;
        stagingDescription.CpuAccessFlags = SharpDX.Direct3D11.CpuAccessFlags.Read;

        using var staging = new SharpDX.Direct3D11.Texture2D(d3dDevice, stagingDescription);
        d3dDevice.ImmediateContext.CopyResource(shared, staging);
        var box = d3dDevice.ImmediateContext.MapSubresource(staging, 0, SharpDX.Direct3D11.MapMode.Read, SharpDX.Direct3D11.MapFlags.None);
        var received = new byte[pixels.Length];

        for (var row = 0; row < Size; row++)
        {
            System.Runtime.InteropServices.Marshal.Copy(box.DataPointer + row * box.RowPitch, received, row * Size * 4, Size * 4);
        }

        d3dDevice.ImmediateContext.UnmapSubresource(staging, 0);

        Assert.Equal(pixels, received);
        AssertValidationStayedQuiet();
    }

    /// <summary>Null, with the reason written out, where a share handle could not cross between the two APIs.</summary>
    private SharpDX.Direct3D11.Device? TryCreateDirect3DDeviceOnTheSameGpu(VulkanBackend backend)
    {
        GraphicsLog.Warning = message => output.WriteLine(message);

        var d3dDevice = new SharpDX.Direct3D11.Device(SharpDX.Direct3D.DriverType.Hardware);
        using var dxgiDevice = d3dDevice.QueryInterface<SharpDX.DXGI.Device>();
        using var adapter = dxgiDevice.Adapter;
        var d3dAdapterName = adapter.Description.Description.TrimEnd('\0');

        if (d3dAdapterName == backend.AdapterName)
            return d3dDevice;

        output.WriteLine($"Skipped: Direct3D uses '{d3dAdapterName}', Vulkan '{backend.AdapterName}'");
        d3dDevice.Dispose();
        return null;
    }

    /// <summary>
    /// Resources nobody disposed are released with the backend. The editor keeps textures, shaders and samplers in
    /// static caches for its whole life, and Vulkan requires every one of them gone before the device is.
    /// </summary>
    [Fact]
    public void DisposingTheBackendReleasesWhatWasNeverDisposed()
    {
        var backend = TryCreateBackend();

        if (backend == null)
            return;

        var device = new Device(backend);

        // Deliberately not disposed.
        var texture = new Texture2D(device, Describe(BindFlags.ShaderResource, ResourceUsage.Default));
        _ = new ShaderResourceView(device, texture);
        _ = new Buffer(device, new BufferDescription { SizeInBytes = 16, BindFlags = BindFlags.ConstantBuffer, Usage = ResourceUsage.Default });
        _ = new SamplerState(device, new SamplerStateDescription { Filter = Filter.MinMagMipLinear });

        backend.Dispose();

        AssertValidationStayedQuiet();
    }

    /// <summary>
    /// Between two frames, a resource the submitted frame still reads can be disposed: by an event handler, or by
    /// the finalizer thread. It has to outlive that frame, not just the one before it.
    /// </summary>
    [Fact]
    public void AResourceDisposedBetweenFramesOutlivesTheSubmittedFrame()
    {
        using var backend = TryCreateBackend();

        if (backend == null)
            return;

        var device = new Device(backend);
        var context = device.ImmediateContext;
        var description = new BufferDescription { SizeInBytes = 16, BindFlags = BindFlags.ConstantBuffer, Usage = ResourceUsage.Default };
        using var destination = new Buffer(device, description);

        for (var frameIndex = 0; frameIndex < 4; frameIndex++)
        {
            var source = new Buffer(device, description);
            device.BeginFrame();
            context.CopyResource(source, destination);
            device.EndFrame();
            source.Dispose();
        }

        AssertValidationStayedQuiet();
    }

    /// <summary>
    /// An operator output can still hold a texture whose owner released it frames ago, e.g. a video clip whose decoder
    /// was evicted. A view of it would point at a destroyed image, and drawing with that loses the GPU device.
    /// </summary>
    [Fact]
    public void AViewOfAReleasedTextureStaysEmpty()
    {
        using var backend = TryCreateBackend();

        if (backend == null)
            return;

        var device = new Device(backend);
        var texture = new Texture2D(device, Describe(BindFlags.ShaderResource | BindFlags.RenderTarget | BindFlags.UnorderedAccess,
                                                     ResourceUsage.Default));
        texture.Dispose();

        // Enough frames for the deferred destruction to happen.
        for (var frameIndex = 0; frameIndex < 4; frameIndex++)
        {
            device.BeginFrame();
            device.EndFrame();
        }

        using var shaderView = new ShaderResourceView(device, texture);
        using var targetView = new RenderTargetView(device, texture);
        using var unorderedView = new UnorderedAccessView(device, texture);

        AssertValidationStayedQuiet();
        Assert.True(shaderView.IsDisposed);
        Assert.True(targetView.IsDisposed);
        Assert.True(unorderedView.IsDisposed);
    }

    /// <summary>
    /// The validation layer reports through the backend's messenger, and the count is process-wide, so a
    /// test that pushes it up fails even if its own pixels looked right.
    /// </summary>
    private void AssertValidationStayedQuiet()
    {
        if (_validationErrorsAtStart < 0)
            return;

        Assert.Equal(_validationErrorsAtStart, VulkanBackend.ValidationErrorCount);
    }

    private static Texture2DDescription Describe(BindFlags bindFlags, ResourceUsage usage, CpuAccessFlags cpuAccess = CpuAccessFlags.None)
        => new()
               {
                   Width = Size,
                   Height = Size,
                   MipLevels = 1,
                   ArraySize = 1,
                   Format = Format.R8G8B8A8_UNorm,
                   SampleDescription = new SampleDescription(1, 0),
                   BindFlags = bindFlags,
                   Usage = usage,
                   CpuAccessFlags = cpuAccess,
               };

    /// <summary>Null when the machine has no usable Vulkan device, which is not a test failure.</summary>
    private VulkanBackend? TryCreateBackend()
    {
        try
        {
            GraphicsLog.Error = message => output.WriteLine(message);
            var backend = new VulkanBackend(enableValidation: true);
            _validationErrorsAtStart = VulkanBackend.ValidationErrorCount;
            return backend;
        }
        catch (Exception exception)
        {
            output.WriteLine($"Skipped: no Vulkan device ({exception.Message})");
            return null;
        }
    }

    private const int Size = 4;
    private int _validationErrorsAtStart = -1;

    /// <summary>What the pixel shader declares, as the shader compiler's reflection would report it.</summary>
    private static ShaderBinding[] PixelBindings =>
        [
            new(0, ShaderSlots.BaseOf(ShaderStage.Pixel) + ShaderSlots.SamplerBase, BindingKind.Sampler, "TexSampler"),
            new(0, ShaderSlots.BaseOf(ShaderStage.Pixel) + ShaderSlots.ConstantBufferBase, BindingKind.ConstantBuffer, "ParamConstants"),
            new(0, ShaderSlots.BaseOf(ShaderStage.Pixel) + ShaderSlots.ShaderResourceBase, BindingKind.SampledTexture, "InputTexture"),
        ];

    private static byte[] VertexSpirv { get; } = Convert.FromBase64String(
"AwIjBwAFAQAAACgAOQAAAAAAAAARAAIASxEAABEAAgABAAAADgADAAAAAAABAAAADwAJAAAAAAACAAAAbWFpbgAAAAA0AAAAOAAA"
            + "ABAAAAAOAAAAAwADAAsAAAABAAAABQAEAB8AAABxdWFkAAAAAAUACgA4AAAAZW50cnlQb2ludFBhcmFtX3ZzTWFpbi50ZXhDb29y"
            + "ZAAFAAQAAgAAAHZzTWFpbgAARwAEAA4AAAALAAAASBEAAEcABAAQAAAACwAAACoAAABHAAQANAAAAAsAAAAAAAAARwAEADgAAAAe"
            + "AAAAAAAAABMAAgABAAAAIQADAAMAAAABAAAAFgADAAYAAAAgAAAAFwAEAAcAAAAGAAAABAAAABcABAAIAAAABgAAAAIAAAAVAAQA"
            + "CwAAACAAAAABAAAAIAAEAA0AAAABAAAACwAAABUABAASAAAAIAAAAAAAAAArAAQACwAAABUAAAABAAAAKwAEABIAAAAXAAAAAgAA"
            + "ACsABAAGAAAAKAAAAAAAAEArAAQABgAAACkAAAAAAADALAAFAAgAAAAnAAAAKAAAACkAAAArAAQABgAAACwAAAAAAIC/KwAEAAYA"
            + "AAAtAAAAAACAPywABQAIAAAAKwAAACwAAAAtAAAAKwAEAAYAAAAvAAAAAAAAACAABAAzAAAAAwAAAAcAAAAgAAQANwAAAAMAAAAI"
            + "AAAAOwAEAA0AAAAOAAAAAQAAADsABAANAAAAEAAAAAEAAAA7AAQAMwAAADQAAAADAAAAOwAEADcAAAA4AAAAAwAAADYABQABAAAA"
            + "AgAAAAAAAAADAAAA+AACAAQAAAA9AAQACwAAAAwAAAAOAAAAPQAEAAsAAAAPAAAAEAAAAIIABQALAAAAEQAAAA8AAAAMAAAAfAAE"
            + "ABIAAAATAAAAEQAAAMQABQASAAAAFAAAABMAAAAVAAAAxwAFABIAAAAWAAAAFAAAABcAAABwAAQABgAAABgAAAAWAAAAPQAEAAsA"
            + "AAAZAAAADgAAAD0ABAALAAAAGgAAABAAAACCAAUACwAAABsAAAAaAAAAGQAAAHwABAASAAAAHAAAABsAAADHAAUAEgAAAB0AAAAc"
            + "AAAAFwAAAHAABAAGAAAAHgAAAB0AAABQAAUACAAAAB8AAAAYAAAAHgAAAIUABQAIAAAAJgAAAB8AAAAnAAAAgQAFAAgAAAAqAAAA"
            + "JgAAACsAAABQAAYABwAAAC4AAAAqAAAALwAAAC0AAAA+AAMANAAAAC4AAAA+AAMAOAAAAB8AAAD9AAEAOAABAA==");

    private static byte[] PixelSpirv { get; } = Convert.FromBase64String(
"AwIjBwAFAQAAACgAIgAAAAAAAAARAAIAAQAAAA4AAwAAAAAAAQAAAA8ACgAEAAAAAgAAAG1haW4AAAAADQAAABEAAAAZAAAAIQAA"
            + "AAkAAAAQAAMAAgAAAAcAAAADAAMACwAAAAEAAAAFAAYACQAAAGlucHV0LnRleENvb3JkAAAFAAYADQAAAElucHV0VGV4dHVyZQAA"
            + "AAAFAAUAEQAAAFRleFNhbXBsZXIAAAUABQAVAAAAX19zYW1wbGVkAAAABQANABcAAABTTEFOR19QYXJhbWV0ZXJHcm91cF9QYXJh"
            + "bUNvbnN0YW50c19kZWZhdWx0AAYABQAXAAAAAAAAAFRpbnQAAAAABQAGABkAAABQYXJhbUNvbnN0YW50cwAABQAIACEAAABlbnRy"
            + "eVBvaW50UGFyYW1fcHNNYWluAAAFAAQAAgAAAHBzTWFpbgAARwAEAAkAAAAeAAAAAAAAAEcABAANAAAAIQAAAOgAAABHAAQADQAA"
            + "ACIAAAAAAAAARwAEABEAAAAhAAAAyAAAAEcABAARAAAAIgAAAAAAAABHAAMAFwAAAAIAAABIAAUAFwAAAAAAAAAjAAAAAAAAAEcA"
            + "BAAZAAAAIQAAANgAAABHAAQAGQAAACIAAAAAAAAARwAEACEAAAAeAAAAAAAAABMAAgABAAAAIQADAAMAAAABAAAAFgADAAUAAAAg"
            + "AAAAFwAEAAYAAAAFAAAAAgAAACAABAAIAAAAAQAAAAYAAAAZAAkACgAAAAUAAAABAAAAAgAAAAAAAAAAAAAAAQAAAAAAAAAgAAQA"
            + "DAAAAAAAAAAKAAAAGgACAA4AAAAgAAQAEAAAAAAAAAAOAAAAGwADABIAAAAKAAAAFwAEABQAAAAFAAAABAAAAB4AAwAXAAAAFAAA"
            + "ACAABAAYAAAAAgAAABcAAAAVAAQAGgAAACAAAAABAAAAKwAEABoAAAAbAAAAAAAAACAABAAcAAAAAgAAABQAAAAgAAQAIAAAAAMA"
            + "AAAUAAAAOwAEAAgAAAAJAAAAAQAAADsABAAMAAAADQAAAAAAAAA7AAQAEAAAABEAAAAAAAAAOwAEABgAAAAZAAAAAgAAADsABAAg"
            + "AAAAIQAAAAMAAAA2AAUAAQAAAAIAAAAAAAAAAwAAAPgAAgAEAAAAPQAEAAYAAAAHAAAACQAAAD0ABAAKAAAACwAAAA0AAAA9AAQA"
            + "DgAAAA8AAAARAAAAVgAFABIAAAATAAAACwAAAA8AAABXAAYAFAAAABUAAAATAAAABwAAAAAAAABBAAUAHAAAAB0AAAAZAAAAGwAA"
            + "AD0ABAAUAAAAHgAAAB0AAACFAAUAFAAAAB8AAAAVAAAAHgAAAD4AAwAhAAAAHwAAAP0AAQA4AAEA");
}
