#nullable enable
using T3.Core.Rendering;
using T3.Graphics.Compat;
using DeviceTexture = T3.Graphics.Compat.Texture2D;

namespace Lib.Utils;

internal sealed class IndexedVisibilityPass : IDisposable
{
    // Also allows exercising the macOS command producer on a Vulkan test machine.
    internal static readonly bool CpuCommands = OperatingSystem.IsMacOS()
        || Environment.GetEnvironmentVariable("TIXL_CPU_INDEXED_INDIRECT") == "1";
    private IndexedCommand[] _cpuCommands = [];

    [StructLayout(LayoutKind.Sequential)]
    private struct IndexedCommand
    {
        public uint IndexCount, InstanceCount, FirstIndex;
        public int VertexOffset;
        public uint FirstInstance;
    }

    internal const string MeshShader = "Lib:shaders/3d/mesh/DrawMeshLod.hlsl";
    private const string ShaderPath = "Lib:shaders/3d/mesh/MeshVisibilityCulling.hlsl";
    private readonly Resource<ComputeShader> _classify, _classifyDepth, _classifyLodDepth, _reduce, _reduceMs;
    private readonly Resource<VertexShader> _vertexShader;
    private readonly Resource<PixelShader> _pixelShader;
    private readonly BufferWithViews _commands = new(), _tiles = new();
    private Buffer? _parameters;
    private readonly Buffer?[] _lodParameters = new Buffer?[3];
    private RasterizerState? _rasterizer;
    private ShaderResourceView? _depthView;
    internal string? Warning { get; private set; }

    internal IndexedVisibilityPass(Instance owner)
    {
        _classify = ResourceManager.CreateShaderResource<ComputeShader>(ShaderPath, owner, () => "classify");
        _classifyDepth = ResourceManager.CreateShaderResource<ComputeShader>(ShaderPath, owner, () => "classifyDepth");
        _classifyLodDepth = ResourceManager.CreateShaderResource<ComputeShader>(ShaderPath, owner, () => "classifyLodDepth");
        _reduce = ResourceManager.CreateShaderResource<ComputeShader>(ShaderPath, owner, () => "reduceDepth");
        _reduceMs = ResourceManager.CreateShaderResource<ComputeShader>(ShaderPath, owner, () => "reduceDepthMS");
        _vertexShader = ResourceManager.CreateShaderResource<VertexShader>(MeshShader, owner, () => "vsMesh");
        _pixelShader = ResourceManager.CreateShaderResource<PixelShader>(MeshShader, owner, () => "psMain");
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct Part
    {
        public Vector3 Lower;
        public int First;
        public Vector3 Upper;
        public int Count;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Parameters
    {
        public Matrix4x4 ObjectToClip;
        public Vector2 ViewSize;
        public int PartCount, TilesX, GroupsX, Flags;
        public Vector2 LodRangeSquared;
        public Matrix4x4 ObjectToCamera;
    }

    internal void Draw(EvaluationContext context, ShaderResourceView vertices, Buffer indices, int indexOffset,
                       int sourceTriangles, int baselineTriangles, ShaderResourceView parts, int partCount, Part[] cpuParts, bool culling, ref bool depthTilesReady,
                       ShaderResourceView? lodReference = null, Part[]? cpuReference = null, Vector2 lodRangeSquared = default,
                       IVisibilityMeshDraw? renderer = null, int lodTier = 0)
    {
        Warning = null;
        if (_commands.ElementCount != partCount)
        {
            _commands.Dispose();
            const int stride = DeviceContext.DrawIndexedInstancedIndirectArgsStride;
            _commands.Buffer = new Buffer(ResourceManager.Device, checked(partCount * stride), ResourceUsage.Default,
                                          BindFlags.UnorderedAccess, CpuAccessFlags.None,
                                          ResourceOptionFlags.BufferStructured | ResourceOptionFlags.DrawIndirectArguments, stride);
            ResourceManager.CreateStructuredBufferUav(_commands.Buffer, UnorderedAccessViewBufferFlags.None, ref _commands.Uav);
        }
        var dc = ResourceManager.Device.ImmediateContext;
        var view = dc.Rasterizer.GetViewport();
        var depth = dc.OutputMerger.DepthStencilTarget?.Resource as DeviceTexture;
        var vs = renderer == null ? _vertexShader.GetValue(context) : renderer.GetIndexedShader(context);
        var ps = renderer == null ? _pixelShader.GetValue(context) : null;
        if (vs == null || (renderer == null && ps == null))
        {
            Warning = "The indirect draw shaders could not be loaded.";
            return;
        }
        var width = view.Width > 0 ? view.Width : context.RequestedResolution.Width;
        var height = view.Height > 0 ? view.Height : context.RequestedResolution.Height;
        var depthTest = culling && (renderer == null || renderer.DepthTest.GetValue(context));
        var canSample = depthTest && depth != null && depth.Description.ArraySize == 1
                        && depth.Description.Format is Format.D32_Float or Format.R32_Typeless
                        && (depth.Description.BindFlags & BindFlags.ShaderResource) != 0
                        && view.X == 0 && view.Y == 0 && view.MinDepth == 0 && view.MaxDepth == 1
                        && view.Width == depth.Description.Width && view.Height == depth.Description.Height;
        var ms = canSample && depth!.Description.SampleDescription.Count > 1;
        var reducer = canSample ? (ms ? _reduceMs : _reduce).GetValue(context) : null;
        var needsClassifier = !CpuCommands || reducer != null;
        bool compactDepth = reducer != null && lodReference != null && !CpuCommands;
        int drawCount = compactDepth ? (partCount + 1) / 2 : partCount;
        var classifier = reducer == null ? _classify : compactDepth ? _classifyLodDepth : _classifyDepth;
        var cs = needsClassifier ? classifier.GetValue(context) : null;
        if (needsClassifier && cs == null)
        {
            Warning = "The indirect classification shader could not be loaded.";
            return;
        }
        if (depthTest && reducer == null)
            Warning ??= "Depth culling needs a sampleable full-viewport D32 render target. Drawing without depth rejection.";
        if (_depthView != null && _depthView.Resource != depth)
            GraphicsUtilities.Dispose(ref _depthView);
        var tilesX = ((int)width + 7) / 8;
        var tilesY = ((int)height + 7) / 8;
        var groups = reducer == null || compactDepth ? (partCount + 63) / 64 : partCount;
        var groupsX = Math.Min(groups, 65535);
        var parameters = new Parameters
        {
            ObjectToClip = context.ObjectToWorld * context.WorldToCamera * context.CameraToClipSpace,
            ViewSize = new Vector2(width, height), PartCount = partCount,
            TilesX = tilesX, GroupsX = groupsX,
            ObjectToCamera = context.ObjectToWorld * context.WorldToCamera,
            LodRangeSquared = lodRangeSquared,
            Flags = (culling ? 0 : 1) | (CpuCommands ? 2 : 0) | (lodReference != null ? 4 : 0)
        };
        var parameterBuffer = compactDepth ? TryUploadLodParameters(dc, lodTier, parameters) : null;
        if (parameterBuffer == null)
        {
            if (_parameters == null)
                ResourceManager.SetupConstBuffer(parameters, ref _parameters);
            else
                ResourceManager.UpdateConstBuffer(parameters, _parameters);
            parameterBuffer = _parameters;
        }

        dc.PushState(StateGroups.All);
        try
        {
            if (CpuCommands)
                UploadCpuCommands(dc, parameters, cpuParts, cpuReference);
            var stage = dc.ComputeShader;
            stage.SetConstantBuffer(0, parameterBuffer);
            if (reducer != null && !depthTilesReady)
            {
                _depthView ??= new ShaderResourceView(ResourceManager.Device, depth!, new ShaderResourceViewDescription
                {
                    Format = Format.R32_Float,
                    Dimension = ms ? ShaderResourceViewDimension.Texture2DMultisampled : ShaderResourceViewDimension.Texture2D,
                    Texture2D = new ShaderResourceViewDescription.Texture2DResource { MipLevels = 1 }
                });
                if (_tiles.ElementCount != tilesX * tilesY)
                {
                    ResourceManager.SetupStructuredBuffer(checked(tilesX * tilesY * 4), 4, ref _tiles.Buffer);
                    ResourceManager.CreateStructuredBufferSrv(_tiles.Buffer, ref _tiles.Srv);
                    ResourceManager.CreateStructuredBufferUav(_tiles.Buffer, UnorderedAccessViewBufferFlags.None, ref _tiles.Uav);
                }
                stage.Set(reducer);
                stage.SetShaderResource(ms ? 2 : 1, _depthView);
                stage.SetUnorderedAccessView(1, _tiles.Uav);
                dc.Dispatch((tilesX + 7) / 8, tilesY, 1);
                stage.SetUnorderedAccessView(1, null);
                stage.SetShaderResource(ms ? 2 : 1, null);
                depthTilesReady = true;
            }

            if (cs != null)
            {
                stage.Set(cs);
                stage.SetShaderResource(0, parts);
                stage.SetShaderResource(4, lodReference);
                stage.SetShaderResource(3, reducer == null ? null : _tiles.Srv);
                stage.SetUnorderedAccessView(0, _commands.Uav);
                dc.Dispatch(groupsX, (groups + groupsX - 1) / groupsX, 1);
                stage.SetUnorderedAccessView(0, null);
            }

            if (renderer != null)
            {
                var previous = renderer.Batch;
                var wasActive = IndexedMeshBatch.IsMaterialDrawActive;
                try
                {
                    renderer.Batch = new IndexedMeshBatch(vs, indices, indexOffset, _commands.Buffer!, drawCount, sourceTriangles, baselineTriangles);
                    IndexedMeshBatch.IsMaterialDrawActive = true;
                    renderer.DrawCommand.GetValue(context);
                }
                finally
                {
                    IndexedMeshBatch.IsMaterialDrawActive = wasActive;
                    renderer.Batch = previous;
                }
                return;
            }

            dc.InputAssembler.InputLayout = null;
            dc.InputAssembler.PrimitiveTopology = PrimitiveTopology.TriangleList;
            dc.InputAssembler.SetIndexBuffer(indices, Format.R32_UInt, indexOffset);
            dc.VertexShader.Set(vs);
            dc.VertexShader.SetConstantBuffer(0, parameterBuffer);
            dc.VertexShader.SetShaderResource(4, vertices);
            dc.GeometryShader.Set(null);
            dc.PixelShader.Set(ps);
            // GeometryToMesh and DrawMeshUnlit treat counterclockwise geometry faces as front-facing.
            dc.Rasterizer.State = _rasterizer ??= new RasterizerState(ResourceManager.Device, new RasterizerStateDescription
            {
                FillMode = FillMode.Solid, CullMode = CullMode.Back, IsFrontCounterClockwise = true, IsDepthClipEnabled = true
            });
            dc.OutputMerger.DepthStencilState = DefaultRenderingStates.DefaultDepthStencilState;
            dc.OutputMerger.BlendState = DefaultRenderingStates.DisabledBlendState;
            dc.DrawIndexedInstancedIndirect(_commands.Buffer!, 0, drawCount, DeviceContext.DrawIndexedInstancedIndirectArgsStride, sourceTriangles, baselineTriangles);
        }
        finally
        {
            dc.PopState();
        }
    }

    private unsafe Buffer? TryUploadLodParameters(DeviceContext dc, int tier, in Parameters values)
    {
        // Each tier writes once per evaluation. Discard mapping lets the backend keep
        // in-flight frame data intact without a device-local transfer between draws.
        var buffer = _lodParameters[tier] ??= new Buffer(ResourceManager.Device, sizeof(Parameters),
                                                        ResourceUsage.Dynamic, BindFlags.ConstantBuffer,
                                                        CpuAccessFlags.Write, ResourceOptionFlags.None, 0);
        var mapped = dc.MapSubresource(buffer, 0, MapMode.WriteDiscard, MapFlags.None);
        if (mapped.IsEmpty) return null;
        *(Parameters*)mapped.DataPointer = values;
        dc.UnmapSubresource(buffer, 0);
        return buffer;
    }

    private void UploadCpuCommands(DeviceContext dc, in Parameters p, Part[] cpuParts, Part[]? cpuReference)
    {
        int partCount = p.PartCount;
        if (_cpuCommands.Length != partCount)
            _cpuCommands = new IndexedCommand[partCount];

        for (var i = 0; i < partCount; i++)
        {
            ref var part = ref cpuParts[i];
            var common = 63;
            for (var corner = 0; corner < 8 && common != 0 && (p.Flags & 1) == 0; corner++)
            {
                var pos = new Vector4((corner & 1) == 0 ? part.Lower.X : part.Upper.X,
                                      (corner & 2) == 0 ? part.Lower.Y : part.Upper.Y,
                                      (corner & 4) == 0 ? part.Lower.Z : part.Upper.Z, 1);
                var h = Vector4.Transform(pos, p.ObjectToClip);
                common &= (h.X < -h.W ? 1 : 0) | (h.X > h.W ? 2 : 0)
                        | (h.Y < -h.W ? 4 : 0) | (h.Y > h.W ? 8 : 0)
                        | (h.Z < 0 ? 16 : 0) | (h.Z > h.W ? 32 : 0);
            }
            bool visible = common == 0 || (p.Flags & 1) != 0;
            if (visible && (p.Flags & 4) != 0)
            {
                ref var reference = ref cpuReference![i];
                var center = (reference.Lower + reference.Upper) * 0.5f;
                float distanceSquared = Vector3.Transform(center, p.ObjectToCamera).LengthSquared();
                visible = distanceSquared >= p.LodRangeSquared.X && distanceSquared < p.LodRangeSquared.Y;
            }
            _cpuCommands[i] = new IndexedCommand
            {
                IndexCount = (uint)(part.Count),
                FirstIndex = (uint)(part.First),
                InstanceCount = visible ? 1u : 0u
            };
        }
        dc.UpdateSubresource(_commands.Buffer!, 0, MemoryMarshal.AsBytes(_cpuCommands.AsSpan()), 0, 0);
    }

    public void Dispose()
    {
        _tiles.Dispose();
        _commands.Dispose();
        _parameters?.Dispose();
        foreach (var buffer in _lodParameters) buffer?.Dispose();
        _depthView?.Dispose();
        _rasterizer?.Dispose();
    }
}
