using System.Numerics;
using T3.Core.DataTypes;
using T3.Core.Resource.ShaderCompiling;
using T3.Graphics;
using T3.Graphics.Compat;
using T3.Graphics.Vulkan;
using Xunit;
using Xunit.Abstractions;
using Buffer = T3.Graphics.Compat.Buffer;
using Format = T3.Graphics.Format;
using PixelShader = T3.Core.DataTypes.PixelShader;
using VertexShader = T3.Core.DataTypes.VertexShader;
using Texture2D = T3.Graphics.Compat.Texture2D;

namespace Core.Tests;

/// <summary>
/// Draws a mesh the way an operator graph does, with TiXL's own mesh-Draw.hlsl: vertices and face indices in
/// structured buffers read through SV_VertexID, four constant buffers, two samplers, four 2D maps and a
/// cube map. The single-triangle tests cover none of that, and a graph that draws a mesh is the first thing
/// to exercise it.
/// </summary>
[Collection("Vulkan")]
public class MeshDrawTests(ITestOutputHelper output)
{
    private const int Size = 64;
    private const int VertexStride = 80;   // PbrVertex: 20 floats.
    private const int TriangleCount = 1;

    [Fact]
    public void AMeshDrawBindsEverythingTheShaderDeclares()
    {
        using var backend = TryCreateBackend();

        if (backend == null)
            return;

        var shaders = RepositoryShaderFolder();

        if (shaders == null || SlangShaderCompiler.FindCompiler() == null)
        {
            output.WriteLine("Skipped: slangc or the operator shaders are not available here.");
            return;
        }

        var device = new Device(backend);
        var context = device.ImmediateContext;
        var compiler = new SlangShaderCompiler(device);
        var path = Path.Combine(shaders, "3d", "mesh", "mesh-Draw.hlsl");
        Assert.True(File.Exists(path), path);

        var source = File.ReadAllText(path);

        Assert.True(TryCompile<VertexShader>(compiler, source, "vsMain", shaders, Path.GetFileName(path), out var vertexBlob, out var reason), reason);
        Assert.True(TryCompile<PixelShader>(compiler, source, "psMain", shaders, Path.GetFileName(path), out var pixelBlob, out reason), reason);

        Assert.True(SpirvBlob.TryUnpack(vertexBlob!, out var vertexSpirv, out var vertexBindings, out _));
        Assert.True(SpirvBlob.TryUnpack(pixelBlob!, out var pixelSpirv, out var pixelBindings, out _));
        output.WriteLine($"vs: {vertexBindings.Length} bindings, ps: {pixelBindings.Length} bindings");

        using var vertexShader = new T3.Graphics.Compat.VertexShader(device, backend.CreateShader(ShaderStage.Vertex, vertexSpirv, "vsMain", vertexBindings, "vs"));
        using var pixelShader = new T3.Graphics.Compat.PixelShader(device, backend.CreateShader(ShaderStage.Pixel, pixelSpirv, "psMain", pixelBindings, "ps"));

        // The resources the shader declares, all of them - an unbound slot is a separate test.
        using var vertices = StructuredBuffer(device, VertexStride, 3);
        using var faces = StructuredBuffer(device, 12, TriangleCount);
        using var verticesView = new ShaderResourceView(device, vertices);
        using var facesView = new ShaderResourceView(device, faces);

        using var transforms = ConstantBuffer(device, 640);
        using var parameters = ConstantBuffer(device, 256);
        using var fog = ConstantBuffer(device, 256);
        using var lights = ConstantBuffer(device, 1024);

        using var sampler = new SamplerState(device,
                                             new SamplerStateDescription
                                                 {
                                                     Filter = Filter.MinMagMipLinear,
                                                     AddressU = TextureAddressMode.Wrap,
                                                     AddressV = TextureAddressMode.Wrap,
                                                     AddressW = TextureAddressMode.Wrap,
                                                     MaximumLod = float.MaxValue,
                                                 });

        var maps = new List<ShaderResourceView>();
        var textures = new List<Texture2D>();

        for (var i = 0; i < 5; i++)
        {
            var map = new Texture2D(device, Describe2D());
            textures.Add(map);
            maps.Add(new ShaderResourceView(device, map));
        }

        using var cube = new Texture2D(device, DescribeCube());
        using var cubeView = new ShaderResourceView(device, cube);

        using var target = new Texture2D(device, Describe2D(BindFlags.RenderTarget | BindFlags.ShaderResource));
        using var targetView = new RenderTargetView(device, target);
        using var depthState = new DepthStencilState(device, new DepthStencilStateDescription { IsDepthEnabled = false });
        using var rasterizer = new RasterizerState(device,
                                                   new RasterizerStateDescription
                                                       {
                                                           FillMode = FillMode.Solid,
                                                           CullMode = CullMode.None,
                                                           IsDepthClipEnabled = true,
                                                       });

        device.BeginFrame();
        context.OutputMerger.SetTargets(targetView);
        context.OutputMerger.SetDepthStencilState(depthState);
        context.Rasterizer.State = rasterizer;
        context.Rasterizer.SetViewport(0, 0, Size, Size);
        context.ClearRenderTargetView(targetView, new Vector4(0, 0, 0, 1));

        context.InputAssembler.PrimitiveTopology = PrimitiveTopology.TriangleList;
        context.VertexShader.Set(vertexShader);
        context.PixelShader.Set(pixelShader);

        // Both stages read the same t0/t1 and the transforms, which is what the mesh operators bind.
        foreach (var stage in new ShaderStageState[] { context.VertexShader, context.PixelShader })
        {
            stage.SetConstantBuffer(0, transforms);
            stage.SetConstantBuffer(1, parameters);
            stage.SetConstantBuffer(2, fog);
            stage.SetConstantBuffer(3, lights);
            stage.SetShaderResource(0, verticesView);
            stage.SetShaderResource(1, facesView);

            for (var i = 0; i < maps.Count; i++)
            {
                stage.SetShaderResource(2 + i, maps[i]);
            }

            stage.SetShaderResource(6, cubeView);
            stage.SetSampler(0, sampler);
            stage.SetSampler(1, sampler);
        }

        context.Draw(TriangleCount * 3, 0);
        device.EndFrame();

        foreach (var view in maps)
        {
            view.Dispose();
        }

        foreach (var texture in textures)
        {
            texture.Dispose();
        }

        AssertValidationStayedQuiet();
    }

    /// <summary>
    /// A matrix goes from System.Numerics through a constant buffer into HLSL exactly as the Transforms
    /// buffer does - transposed on the CPU, because Numerics stores rows and HLSL's default packing reads
    /// columns - and <c>mul(v, M)</c> in the shader has to agree with the CPU. A layout that disagrees
    /// transposes every matrix, which a near-identity 2D transform survives and a perspective one does not.
    /// </summary>
    [Fact]
    public void AMatrixFromTheCpuTransformsAVectorTheSameWayInTheShader()
    {
        using var backend = TryCreateBackend();

        if (backend == null)
            return;

        var shaders = RepositoryShaderFolder();

        if (shaders == null || SlangShaderCompiler.FindCompiler() == null)
        {
            output.WriteLine("Skipped: slangc or the operator shaders are not available here.");
            return;
        }

        const string source = """
                              cbuffer Transforms : register(b0)
                              {
                                  float4x4 Transform;
                              }

                              RWStructuredBuffer<float4> Result : register(u0);

                              [numthreads(1, 1, 1)]
                              void main()
                              {
                                  Result[0] = mul(float4(1, 2, 3, 1), Transform);
                              }
                              """;

        var device = new Device(backend);
        var context = device.ImmediateContext;
        var compiler = new SlangShaderCompiler(device);

        Assert.True(TryCompile<T3.Core.DataTypes.ComputeShader>(compiler, source, "main", shaders, "matrix.hlsl", out var blob, out var reason), reason);
        Assert.True(SpirvBlob.TryUnpack(blob!, out var spirv, out var bindings, out _));
        using var shader = new T3.Graphics.Compat.ComputeShader(device, backend.CreateShader(ShaderStage.Compute, spirv, "main", bindings, "matrix"));

        // Non-symmetric, with a translation: a transposed matrix moves that into the w column and is obvious.
        var matrix = Matrix4x4.CreateRotationZ(0.3f) * Matrix4x4.CreateTranslation(10, 20, 30);
        var expected = Vector4.Transform(new Vector4(1, 2, 3, 1), matrix);

        // What TransformBufferLayout uploads.
        var uploaded = Matrix4x4.Transpose(matrix);
        var matrixBytes = System.Runtime.InteropServices.MemoryMarshal.AsBytes(new ReadOnlySpan<Matrix4x4>(ref uploaded)).ToArray();

        using var constants = new Buffer(device,
                                         new BufferDescription
                                             {
                                                 SizeInBytes = 64,
                                                 BindFlags = BindFlags.ConstantBuffer,
                                                 Usage = ResourceUsage.Dynamic,
                                                 CpuAccessFlags = CpuAccessFlags.Write,
                                             },
                                         matrixBytes);

        using var result = new Buffer(device,
                                      new BufferDescription
                                          {
                                              SizeInBytes = 16,
                                              BindFlags = BindFlags.UnorderedAccess,
                                              Usage = ResourceUsage.Default,
                                              OptionFlags = ResourceOptionFlags.BufferStructured,
                                              StructureByteStride = 16,
                                          });
        using var resultView = new UnorderedAccessView(device, result);

        using var staging = new Buffer(device,
                                       new BufferDescription
                                           {
                                               SizeInBytes = 16,
                                               Usage = ResourceUsage.Staging,
                                               CpuAccessFlags = CpuAccessFlags.Read,
                                           });

        device.BeginFrame();
        context.ComputeShader.Set(shader);
        context.ComputeShader.SetConstantBuffer(0, constants);
        context.ComputeShader.SetUnorderedAccessView(0, resultView);
        context.Dispatch(1, 1, 1);
        context.CopyResource(result, staging);
        device.EndFrame();

        device.BeginFrame();
        var box = context.MapSubresource(staging, 0, MapMode.Read, MapFlags.None);
        var values = new float[4];
        System.Runtime.InteropServices.Marshal.Copy(box.DataPointer, values, 0, 4);
        context.UnmapSubresource(staging, 0);
        device.EndFrame();

        var actual = new Vector4(values[0], values[1], values[2], values[3]);
        output.WriteLine($"expected {expected}, shader {actual}");

        Assert.Equal(expected.X, actual.X, 3);
        Assert.Equal(expected.Y, actual.Y, 3);
        Assert.Equal(expected.Z, actual.Z, 3);
        Assert.Equal(expected.W, actual.W, 3);
        AssertValidationStayedQuiet();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task IndexedMeshCullsDrawRangesOnGpu(bool pairLodRanges)
    {
        using var backend = TryCreateBackend();
        var shaders = RepositoryShaderFolder();
        if (backend == null || shaders == null || SlangShaderCompiler.FindCompiler() == null)
        {
            output.WriteLine("Skipped: a Vulkan device, slangc and the repository shaders are required.");
            return;
        }
        var device = new Device(backend);
        var dc = device.ImmediateContext;
        var compiler = new SlangShaderCompiler(device);
        const string name = "MeshVisibilityCulling.hlsl";
        var source = File.ReadAllText(Path.Combine(shaders, "3d", "mesh", name));
        GpuShader Compile<T>(string entry, ShaderStage stage) where T : AbstractShader
        {
            var file = stage == ShaderStage.Compute ? name : "DrawMeshLod.hlsl";
            var code = file == name ? source : File.ReadAllText(Path.Combine(shaders, "3d", "mesh", file));
            Assert.True(TryCompile<T>(compiler, code, entry, shaders, file, out var blob, out var message), message);
            Assert.True(SpirvBlob.TryUnpack(blob!, out var spirv, out var bindings, out _));
            return backend.CreateShader(stage, spirv, entry, bindings, entry);
        }
        using var reduce = new T3.Graphics.Compat.ComputeShader(device, Compile<T3.Core.DataTypes.ComputeShader>("reduceDepth", ShaderStage.Compute));
        var classifyEntry = pairLodRanges ? "classifyLodDepth" : "classifyDepth";
        using var classify = new T3.Graphics.Compat.ComputeShader(device, Compile<T3.Core.DataTypes.ComputeShader>(classifyEntry, ShaderStage.Compute));
        using var vs = new T3.Graphics.Compat.VertexShader(device, Compile<VertexShader>("vsMesh", ShaderStage.Vertex));
        using var ps = new T3.Graphics.Compat.PixelShader(device, Compile<PixelShader>("psMain", ShaderStage.Pixel));
        using var ms = Compile<T3.Core.DataTypes.ComputeShader>("reduceDepthMS", ShaderStage.Compute);

        const int count = 5;
        float U(int bits) => BitConverter.Int32BitsToSingle(bits);
        Buffer Upload(float[] values, BindFlags bind, int stride = 0) =>
            new(device, new BufferDescription
            {
                SizeInBytes = values.Length * 4, BindFlags = bind, Usage = ResourceUsage.Immutable,
                StructureByteStride = stride, OptionFlags = stride > 0 ? ResourceOptionFlags.BufferStructured : 0
            }, System.Runtime.InteropServices.MemoryMarshal.AsBytes<float>(values));

        using var parameters = Upload([1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1,
                                       Size,Size,U(count),U(Size/8), U(1),U(pairLodRanges ? 4 : 0),0,100,
                                       1,0,0,0, 0,1,0,0, 0,0,1,0, 0,0,0,1], BindFlags.ConstantBuffer);
        // Large foreground, small foreground, outside right, fully occluded, and a near-plane crossing.
        using var parts = Upload([
            -.9f,-.8f,.2f,0, -.1f,.8f,.2f,U(3),
             .35f,-.1f,.2f,U(3), .55f,.1f,.2f,U(3),
             2,0,.2f,0, 3,1,.3f,U(3),
             .2f,.2f,.8f,0, .8f,.8f,.9f,U(3),
             0,0,-.1f,0, .01f,.01f,.1f,U(3)
        ], BindFlags.ShaderResource, 32);
        using var partView = new ShaderResourceView(device, parts);
        Buffer Storage(int elements, int stride, ResourceOptionFlags extra = 0) =>
            new(device, elements * stride, ResourceUsage.Default, BindFlags.ShaderResource | BindFlags.UnorderedAccess,
                CpuAccessFlags.None, ResourceOptionFlags.BufferStructured | extra, stride);
        using var tiles = Storage(Size * Size / 64, 4);
        using var tilesIn = new ShaderResourceView(device, tiles);
        using var tilesOut = new UnorderedAccessView(device, tiles);
        using var args = Storage(count, 20, ResourceOptionFlags.DrawIndirectArguments);
        using var argsOut = new UnorderedAccessView(device, args);
        var depthDesc = Describe2D(BindFlags.DepthStencil | BindFlags.ShaderResource);
        depthDesc.Format = Format.R32_Typeless;
        using var depth = new Texture2D(device, depthDesc);
        using var dsv = new DepthStencilView(device, depth, new DepthStencilViewDescription
        { Format = Format.D32_Float, Dimension = DepthStencilViewDimension.Texture2D });
        using var depthIn = new ShaderResourceView(device, depth, new ShaderResourceViewDescription
        { Format = Format.R32_Float, Dimension = ShaderResourceViewDimension.Texture2D,
          Texture2D = new ShaderResourceViewDescription.Texture2DResource { MipLevels = 1 } });
        using var target = new Texture2D(device, Describe2D(BindFlags.RenderTarget));
        using var targetView = new RenderTargetView(device, target);
        var meshVertices = new T3.Core.Rendering.PbrVertex[6];
        Vector3[] positions = [new(-.9f,-.8f,.2f), new(-.5f,.8f,.2f), new(-.1f,-.8f,.2f),
                               new(.35f,-.1f,.2f), new(.45f,.1f,.2f), new(.55f,-.1f,.2f)];
        for (int i = 0; i < meshVertices.Length; i++)
        {
            meshVertices[i].Position = positions[i];
            meshVertices[i].ColorRgb = i < 3 ? Vector3.UnitX : Vector3.UnitY;
        }
        using var verts = Upload(System.Runtime.InteropServices.MemoryMarshal.Cast<T3.Core.Rendering.PbrVertex, float>(meshVertices.AsSpan()).ToArray(),
                                 BindFlags.ShaderResource, T3.Core.Rendering.PbrVertex.Stride);
        using var vertsIn = new ShaderResourceView(device, verts);
        using var indices = Upload([0,U(1),U(2),U(3),U(4),U(5)], BindFlags.IndexBuffer);

        Assert.Null(dc.RequestTriangleCounts());
        device.BeginFrame();
        dc.OutputMerger.SetTargets(dsv, targetView);
        dc.ClearDepthStencilView(dsv, DepthStencilClearFlags.Depth, .5f, 0);
        dc.ClearRenderTargetView(targetView, Vector4.Zero);
        dc.Rasterizer.SetViewport(0, 0, Size, Size);
        dc.ComputeShader.SetConstantBuffer(0, parameters);
        dc.ComputeShader.Set(reduce);
        dc.ComputeShader.SetShaderResource(1, depthIn);
        dc.ComputeShader.SetUnorderedAccessView(1, tilesOut);
        dc.Dispatch(((Size + 7) / 8 + 7) / 8, (Size + 7) / 8, 1);
        dc.ComputeShader.SetShaderResource(1, null);
        dc.ComputeShader.SetUnorderedAccessView(1, null);
        dc.ComputeShader.Set(classify);
        dc.ComputeShader.SetShaderResource(0, partView);
        if (pairLodRanges)
            dc.ComputeShader.SetShaderResource(4, partView);
        dc.ComputeShader.SetShaderResource(3, tilesIn);
        dc.ComputeShader.SetUnorderedAccessView(0, argsOut);
        dc.Dispatch(pairLodRanges ? 1 : count, 1, 1);
        dc.ComputeShader.SetUnorderedAccessView(0, null);
        dc.VertexShader.Set(vs);
        dc.VertexShader.SetConstantBuffer(0, parameters);
        dc.VertexShader.SetShaderResource(4, vertsIn);
        dc.PixelShader.Set(ps);
        dc.InputAssembler.SetIndexBuffer(indices, Format.R32_UInt, 0);
        dc.DrawIndexedInstancedIndirect(args, 0, pairLodRanges ? 3 : count, 20, sourceTriangleCount: 5, baselineTriangleCount: 9);
        device.EndFrame();

        var records = await backend.ReadbackAsync(args.GpuBuffer!);
        var words = System.Runtime.InteropServices.MemoryMarshal.Cast<byte, int>(records.Data.Span).ToArray();
        if (pairLodRanges)
            Assert.Equal(new[] { 6,1,0,0,0, 0,0,0,0,0, 3,1,0,0,0 }, words[..15]);
        else
            Assert.Equal(new[] { 3,1,0,0,0, 3,1,3,0,0, 3,0,0,0,0, 3,0,0,0,0, 3,1,0,0,0 }, words);
        var image = await backend.ReadbackAsync(target.GpuTexture!, 0, 0);
        Assert.Equal(255, image.Data.Span[32 * image.RowPitch + 16 * 4]);
        Assert.Equal(255, image.Data.Span[32 * image.RowPitch + 46 * 4 + 1]);
        TriangleSubmissionCounts? sample = null;
        for (var frame = 0; frame < 8 && sample == null; frame++)
        {
            device.BeginFrame();
            sample = dc.RequestTriangleCounts();
            device.EndFrame();
        }
        Assert.Equal(new TriangleSubmissionCounts(9, 5, 3), sample);
        output.WriteLine($"Verified the indirect ranges and both mesh colors on {backend.AdapterName}.");
        AssertValidationStayedQuiet();
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DepthTilesPreserveTheFarthestTexelAtOddImageEdges(bool multisampled)
    {
        using var backend = TryCreateBackend();
        var shaders = RepositoryShaderFolder();
        if (backend == null || shaders == null || SlangShaderCompiler.FindCompiler() == null)
            return;

        const int width = 75, height = 19;
        const int tilesX = (width + 7) / 8, tilesY = (height + 7) / 8;
        var device = new Device(backend);
        const string name = "MeshVisibilityCulling.hlsl";
        var source = File.ReadAllText(Path.Combine(shaders, "3d", "mesh", name));
        var compiler = new SlangShaderCompiler(device);
        var entry = multisampled ? "reduceDepthMS" : "reduceDepth";
        Assert.True(TryCompile<T3.Core.DataTypes.ComputeShader>(compiler, source,
                    entry, shaders, name, out var blob, out var reason), reason);
        Assert.True(SpirvBlob.TryUnpack(blob!, out var spirv, out var bindings, out _));
        using var shader = new T3.Graphics.Compat.ComputeShader(device, backend.CreateShader(ShaderStage.Compute, spirv, entry, bindings));
        var pixels = new float[width * height];
        var expected = new float[tilesX * tilesY];
        var rng = new Random(71);
        for (var y = 0; y < height; y++)
        for (var x = 0; x < width; x++)
        {
            float depth = x == 8 && y == 0 || x == width - 1 && y == height - 1 ? 1 : rng.NextSingle();
            if (multisampled)
                depth = (x == 8 && y == 0 || x == width - 1 && y == height - 1) ? 1 : .25f;
            pixels[y * width + x] = depth;
            int tile = y / 8 * tilesX + x / 8;
            expected[tile] = Math.Max(expected[tile], depth);
        }
        var desc = Describe2D();
        desc.Width = width;
        desc.Height = height;
        desc.Format = Format.R32_Float;
        if (multisampled)
        {
            desc.BindFlags |= BindFlags.RenderTarget;
            desc.SampleDescription = new SampleDescription(4, 0);
        }
        using var input = multisampled
                              ? new Texture2D(device, desc)
                              : new Texture2D(device, desc, System.Runtime.InteropServices.MemoryMarshal.AsBytes<float>(pixels));
        using var view = new ShaderResourceView(device, input, new ShaderResourceViewDescription
        {
            Format = Format.R32_Float,
            Dimension = multisampled ? ShaderResourceViewDimension.Texture2DMultisampled : ShaderResourceViewDimension.Texture2D,
            Texture2D = new ShaderResourceViewDescription.Texture2DResource { MipLevels = 1 }
        });
        var constants = new float[24];
        constants[16] = width;
        constants[17] = height;
        constants[19] = BitConverter.Int32BitsToSingle(tilesX);
        using var parameters = new Buffer(device, new BufferDescription { SizeInBytes = 96, BindFlags = BindFlags.ConstantBuffer },
                                          System.Runtime.InteropServices.MemoryMarshal.AsBytes<float>(constants));
        using var tiles = new Buffer(device, expected.Length * 4, ResourceUsage.Default, BindFlags.UnorderedAccess,
                                     CpuAccessFlags.None, ResourceOptionFlags.BufferStructured, 4);
        using var outputView = new UnorderedAccessView(device, tiles);
        var dc = device.ImmediateContext;
        device.BeginFrame();
        if (multisampled) FillSamples();
        dc.ComputeShader.Set(shader);
        dc.ComputeShader.SetConstantBuffer(0, parameters);
        dc.ComputeShader.SetShaderResource(multisampled ? 2 : 1, view);
        dc.ComputeShader.SetUnorderedAccessView(1, outputView);
        dc.Dispatch((tilesX + 7) / 8, tilesY, 1);
        device.EndFrame();
        var result = await backend.ReadbackAsync(tiles.GpuBuffer!);
        Assert.Equal(expected, System.Runtime.InteropServices.MemoryMarshal.Cast<byte, float>(result.Data.Span).ToArray());
        AssertValidationStayedQuiet();

        void FillSamples()
        {
            // Leave one sample clear in two pixels. Reading just sample zero would lose both holes.
            const string fill = """
                float4 vs(uint i : SV_VertexID) : SV_Position
                {
                    float2 uv = float2((i << 1) & 2, i & 2);
                    return float4(uv * 2 - 1, 0, 1);
                }
                float ps(float4 pos : SV_Position, out uint mask : SV_Coverage) : SV_Target
                {
                    uint2 p = (uint2)pos.xy;
                    mask = all(p == uint2(8, 0)) || all(p == uint2(74, 18)) ? 7 : 15;
                    return .25;
                }
                """;
            GpuShader CompileFill<T>(string name, ShaderStage stage) where T : AbstractShader
            {
                Assert.True(TryCompile<T>(compiler, fill, name, shaders, "depthCoverage.hlsl", out var code, out var error), error);
                Assert.True(SpirvBlob.TryUnpack(code!, out var spv, out var layout, out _));
                return backend.CreateShader(stage, spv, name, layout);
            }
            using var vs = new T3.Graphics.Compat.VertexShader(device, CompileFill<VertexShader>("vs", ShaderStage.Vertex));
            using var ps = new T3.Graphics.Compat.PixelShader(device, CompileFill<PixelShader>("ps", ShaderStage.Pixel));
            using var rtv = new RenderTargetView(device, input);
            using var raster = new RasterizerState(device, new RasterizerStateDescription
            { CullMode = CullMode.None, FillMode = FillMode.Solid, IsMultisampleEnabled = true, IsDepthClipEnabled = true });
            dc.OutputMerger.SetTargets(rtv);
            dc.ClearRenderTargetView(rtv, Vector4.One);
            dc.Rasterizer.SetViewport(0, 0, width, height);
            dc.Rasterizer.State = raster;
            dc.VertexShader.Set(vs);
            dc.PixelShader.Set(ps);
            dc.Draw(3, 0);
            dc.OutputMerger.SetTargets((DepthStencilView?)null);
        }
    }

    private static Buffer StructuredBuffer(Device device, int stride, int count)
        => new(device,
               new BufferDescription
                   {
                       SizeInBytes = stride * count,
                       BindFlags = BindFlags.ShaderResource,
                       Usage = ResourceUsage.Default,
                       OptionFlags = ResourceOptionFlags.BufferStructured,
                       StructureByteStride = stride,
                   });

    private static Buffer ConstantBuffer(Device device, int sizeInBytes)
        => new(device,
               new BufferDescription
                   {
                       SizeInBytes = sizeInBytes,
                       BindFlags = BindFlags.ConstantBuffer,
                       Usage = ResourceUsage.Default,
                   });

    private static Texture2DDescription Describe2D(BindFlags bindFlags = BindFlags.ShaderResource)
        => new()
               {
                   Width = Size,
                   Height = Size,
                   MipLevels = 1,
                   ArraySize = 1,
                   Format = Format.R8G8B8A8_UNorm,
                   SampleDescription = new SampleDescription(1, 0),
                   BindFlags = bindFlags,
                   Usage = ResourceUsage.Default,
               };

    private static Texture2DDescription DescribeCube()
        => new()
               {
                   Width = Size,
                   Height = Size,
                   MipLevels = 1,
                   ArraySize = 6,
                   Format = Format.R8G8B8A8_UNorm,
                   SampleDescription = new SampleDescription(1, 0),
                   BindFlags = BindFlags.ShaderResource,
                   Usage = ResourceUsage.Default,
                   OptionFlags = ResourceOptionFlags.TextureCube,
               };

    private static bool TryCompile<TShader>(SlangShaderCompiler compiler, string source, string entryPoint, string shaders, string name,
                                            out byte[]? blob, out string reason)
        where TShader : AbstractShader
    {
        var args = new ShaderCompiler.ShaderCompilationArgs(source, entryPoint, new ShaderFolderConsumer(shaders), name, null);
        return compiler.TryCompileSource<TShader>(args, out blob, out reason);
    }

    private void AssertValidationStayedQuiet()
    {
        if (_validationErrorsAtStart < 0)
            return;

        Assert.Equal(_validationErrorsAtStart, VulkanBackend.ValidationErrorCount);
    }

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

    private static string? RepositoryShaderFolder()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory != null)
        {
            var candidate = Path.Combine(directory.FullName, "Operators", "Lib", "Assets", "shaders");

            if (Directory.Exists(candidate))
                return candidate;

            directory = directory.Parent;
        }

        return null;
    }

    private int _validationErrorsAtStart = -1;

    /// <summary>Points the compiler's include search at the repository's shader folder.</summary>
    private sealed class ShaderFolderConsumer(string assetsFolder) : T3.Core.Resource.IResourceConsumer
    {
        public IReadOnlyList<T3.Core.Resource.IResourcePackage> AvailableResourcePackages =>
            [new ShaderCompiler.ShaderResourcePackage(new FileInfo(Path.Combine(assetsFolder, "any.hlsl")))];

        public T3.Core.Model.SymbolPackage? Package => null;
        public event Action<T3.Core.Resource.IResourceConsumer>? Disposing { add { } remove { } }
    }
}
