#nullable enable
using Lib.mesh.generate;
using Lib.Utils;
using T3.Core.Rendering;
using T3.Graphics.Compat;
using Modes = Lib.mesh.draw.DepthGroup.Modes;
using Part = Lib.Utils.IndexedVisibilityPass.Part;

namespace Lib.mesh.draw;

[Guid("50076194-6ff3-5d98-bb24-646931f6fbcd")]
internal sealed class DrawMeshLod : Instance<DrawMeshLod>, IStatusProvider
{
    [Output(Guid = "ec2c393c-1be4-552d-bd69-1714271dc6c0", DirtyFlagTrigger = DirtyFlagTrigger.Always)]
    public readonly Slot<Command> Output = new();

    [Input(Guid = "723586cc-6286-53b3-a791-0767da31e857")]
    public readonly InputSlot<MeshBuffers> HighMesh = new();

    [Input(Guid = "f22a3d56-b58a-517f-9667-14590301bf34")]
    public readonly InputSlot<MeshBuffers> MediumMesh = new();

    [Input(Guid = "23bd519d-3618-5ba2-9461-6fecce9a2683")]
    public readonly InputSlot<MeshBuffers> LowMesh = new();

    [Input(Guid = "eab4fcc6-cfc5-5825-b774-5795b4dbd9dd")]
    public readonly InputSlot<float> MediumDistance = new();

    [Input(Guid = "afa5d23e-93a2-5d73-8936-b20a3b0bc687")]
    public readonly InputSlot<float> LowDistance = new();

    [Input(Guid = "79304ef7-873e-5c8f-a7c3-bd3ec0674602")]
    public readonly InputSlot<Vector3> LodCenter = new();

    [Input(Guid = "2f329cb4-42ce-4ef0-9603-d6112c145312")]
    public readonly InputSlot<int> RepeatedMeshCount = new();

    [Input(Guid = "d67b5840-73ca-47e4-991f-95fcc8e0f8ab")]
    public readonly InputSlot<Command> HighDraw = new();

    [Input(Guid = "43fec6e8-5b77-46b9-80d0-41650f0a5f02")]
    public readonly InputSlot<Command> MediumDraw = new();

    [Input(Guid = "6ab311ed-3b07-41ad-88b9-dd3c04446064")]
    public readonly InputSlot<Command> LowDraw = new();

    private readonly IndexedVisibilityPass _pass;
    private readonly Resource<ComputeShader> _bounds;
    private readonly Resource<ComputeShader> _objectBounds;
    private readonly MeshBuffers?[] _repeatedMeshes = new MeshBuffers?[3];
    private readonly Tier[] _tiers = [new(), new(), new()];
    private readonly InputSlot<MeshBuffers>[] _meshes;
    private readonly InputSlot<Command>[] _draws;
    private readonly IVisibilityMeshDraw?[] _renderers = new IVisibilityMeshDraw?[3];
    private string? _warning;

    public DrawMeshLod()
    {
        _pass = new IndexedVisibilityPass(this);
        _bounds = ResourceManager.CreateShaderResource<ComputeShader>(IndexedVisibilityPass.MeshShader, this, () => "buildBounds");
        _objectBounds = ResourceManager.CreateShaderResource<ComputeShader>(IndexedVisibilityPass.MeshShader, this, () => "buildObjectBounds");
        _draws = [HighDraw, MediumDraw, LowDraw];
        _meshes = [HighMesh, MediumMesh, LowMesh];
        Output.UpdateAction = Update;
    }

    private void Update(EvaluationContext context)
    {
        _warning = null;
        for (int i = 0; i < _draws.Length; i++)
        {
            var source = _draws[i].FirstConnection;
            _renderers[i] = source?.Parent as IVisibilityMeshDraw;
            if (source != null && _renderers[i] == null)
            {
                _warning = "Connect DrawMesh or DrawMeshUnlit directly to each draw input.";
                return;
            }
        }
        var mode = context.IntVariables.TryGetValue(DepthGroup.ModeVariable, out var groupMode) ? (Modes)groupMode : Modes.Lod;
        bool useLod = mode is Modes.Lod or Modes.Both;
        bool useCulling = mode is Modes.Culling or Modes.Both;
        int objectCount = RepeatedMeshCount.GetValue(context);
        if (objectCount == 0)
            objectCount = DetectRepeatCount(context, useLod);
        if (objectCount > 1)
        {
            DrawRepeated(context, objectCount, useLod, useCulling);
            return;
        }

        int desired = 0;
        if (useLod && Matrix4x4.Invert(context.WorldToCamera, out var cameraToWorld))
        {
            var center = Vector3.Transform(LodCenter.GetValue(context), context.ObjectToWorld);
            var distance = Vector3.Distance(center, cameraToWorld.Translation);
            var medium = MathF.Max(0, MediumDistance.GetValue(context));
            var low = MathF.Max(medium, LowDistance.GetValue(context));
            desired = distance >= low ? 2 : distance >= medium ? 1 : 0;
        }

        // Prefer the nearest finer mesh when a tier is absent, then try coarser ones.
        for (var attempt = 0; attempt < _meshes.Length; attempt++)
        {
            int index = attempt <= desired ? desired - attempt : attempt;
            var slot = _renderers[index]?.Geometry ?? _meshes[index];
            var mesh = slot.GetValue(context);
            if (mesh?.VertexBuffer?.Srv == null || mesh.IndicesBuffer?.Srv == null || mesh.FaceCount <= 0)
                continue;
            if (mesh.VertexBuffer.ElementStride != PbrVertex.Stride || mesh.IndicesBuffer.ElementStride != 12)
            {
                _warning = "Mesh requires TiXL PBR vertices and triangle indices.";
                return;
            }
            var tier = _tiers[index];
            var bounds = _bounds.GetValue(context);
            if (bounds == null)
            {
                _warning = "Could not load the mesh bounds shader.";
                return;
            }
            tier.Prepare(mesh, slot.DirtyFlag.SourceVersion, bounds);
            bool depthTilesReady = false;
            var baseline = mesh.FaceCount;
            if (ResourceManager.Device.ImmediateContext.IsSamplingTriangles)
            {
                // A single-object draw normally evaluates only the selected tier.
                for (int finer = 0; finer < index; finer++)
                {
                    var source = (_renderers[finer]?.Geometry ?? _meshes[finer]).GetValue(context);
                    if (source?.VertexBuffer?.Srv == null || source.IndicesBuffer?.Srv == null || source.FaceCount <= 0)
                        continue;
                    baseline = source.FaceCount;
                    break;
                }
            }
            _pass.Draw(context, mesh.VertexBuffer.Srv, tier.Indices!, mesh.IndicesBuffer.Srv.Description.Buffer.FirstElement * 12,
                       mesh.FaceCount, baseline, tier.Parts.Srv!, tier.Parts.ElementCount, tier.CpuParts, useCulling, ref depthTilesReady, renderer: _renderers[index]);
            _warning = _pass.Warning;
            return;
        }
        _warning = "Connect a mesh to at least one tier.";
    }

    private int DetectRepeatCount(EvaluationContext context, bool useLod)
    {
        int count = 0;
        for (int i = 0; i < _meshes.Length; i++)
        {
            var mesh = _renderers[i]?.Geometry ?? _meshes[i];
            var source = mesh.FirstConnection;
            if (source == null)
                continue;

            // RepeatMeshAtPoints sizes its output from the point SRV, including sliced views.
            if (source.Parent is not RepeatMeshAtPoints repeat || repeat.SymbolChild.IsBypassed || repeat.Result.IsDisabled)
                return 1;

            int copies = repeat.Points.GetValue(context)?.Srv?.Description.Buffer.ElementCount ?? 0;
            if (copies <= 1 || (count != 0 && count != copies))
                return 1;

            count = copies;
            if (!useLod)
                break;
        }
        return count;
    }

    private void DrawRepeated(EvaluationContext context, int count, bool useLod, bool culling)
    {
        var bounds = _objectBounds.GetValue(context);
        if (bounds == null)
        {
            _warning = "Could not load the repeated mesh bounds shader.";
            return;
        }

        int first = -1;
        Array.Clear(_repeatedMeshes);
        for (int i = 0; i < _meshes.Length; i++)
        {
            var slot = _renderers[i]?.Geometry ?? _meshes[i];
            var mesh = slot.GetValue(context);
            if (mesh?.VertexBuffer?.Srv == null || mesh.IndicesBuffer?.Srv == null || mesh.FaceCount <= 0)
                continue;
            if (mesh.FaceCount % count != 0 || mesh.VertexBuffer.ElementStride != PbrVertex.Stride || mesh.IndicesBuffer.ElementStride != 12)
            {
                _warning = "Each tier needs an equal-size triangle range per repeated object, in matching object order.";
                return;
            }
            _tiers[i].Prepare(mesh, slot.DirtyFlag.SourceVersion, bounds, count);
            _repeatedMeshes[i] = mesh;
            if (first < 0) first = i;
            if (!useLod) break;
        }
        if (first < 0)
        {
            _warning = "Connect a mesh to at least one tier.";
            return;
        }

        float medium = MathF.Max(0, MediumDistance.GetValue(context));
        float low = MathF.Max(medium, LowDistance.GetValue(context));
        // Use centers from the finest available tier for every pass. Coarse geometry
        // can have different bounds, especially for asymmetric or low-sided meshes.
        var reference = _tiers[first];
        // All tiers share this target and viewport. Depth from before the first tier is
        // conservative for later opaque draws and stays local to this evaluation.
        bool depthTilesReady = false;
        float start = 0;
        for (int i = first; i < _meshes.Length; i++)
        {
            if (_repeatedMeshes[i] is not { } mesh) continue;
            int next = i + 1;
            while (next < _meshes.Length && _repeatedMeshes[next] == null) next++;
            float end = next == 1 ? medium : next == 2 ? low : float.PositiveInfinity;
            var tier = _tiers[i];
            _pass.Draw(context, mesh.VertexBuffer.Srv!, tier.Indices!, mesh.IndicesBuffer.Srv!.Description.Buffer.FirstElement * 12,
                       mesh.FaceCount, i == first ? mesh.FaceCount : 0, tier.Parts.Srv!, count, tier.CpuParts, culling, ref depthTilesReady,
                       start > 0 || float.IsFinite(end) ? reference.Parts.Srv : null,
                       reference.CpuParts, new Vector2(start * start, end * end), _renderers[i], i);
            _warning ??= _pass.Warning;
            start = end;
        }
    }

    private sealed class Tier : IDisposable
    {
        public Buffer? Indices;
        public readonly BufferWithViews Parts = new();
        public Part[] CpuParts = [];
        private ShaderResourceView? _vertices, _faces;
        private int _version, _objectCount;

        public void Prepare(MeshBuffers mesh, int version, ComputeShader bounds, int objectCount = 0)
        {
            var vertices = mesh.VertexBuffer.Srv!;
            var faces = mesh.IndicesBuffer.Srv!;
            if (_vertices == vertices && _faces == faces && _version == version && _objectCount == objectCount)
                return;
            var device = ResourceManager.Device;
            var dc = device.ImmediateContext;
            var source = mesh.IndicesBuffer.Buffer!;
            if (Indices?.Description.SizeInBytes != source.Description.SizeInBytes)
            {
                var indices = new Buffer(device, new BufferDescription
                {
                    SizeInBytes = source.Description.SizeInBytes, BindFlags = BindFlags.IndexBuffer, Usage = ResourceUsage.Default
                });
                Indices?.Dispose();
                Indices = indices;
            }
            dc.CopyResource(source, Indices);
            int count = objectCount > 0 ? objectCount : 1 + (mesh.FaceCount - 1) / 64;
            if (Parts.ElementCount != count)
            {
                ResourceManager.SetupStructuredBuffer(checked(count * Marshal.SizeOf<Part>()), Marshal.SizeOf<Part>(), ref Parts.Buffer);
                ResourceManager.CreateStructuredBufferSrv(Parts.Buffer, ref Parts.Srv);
                ResourceManager.CreateStructuredBufferUav(Parts.Buffer, UnorderedAccessViewBufferFlags.None, ref Parts.Uav);
            }
            dc.PushState(StateGroups.ComputeShader);
            try
            {
                var cs = dc.ComputeShader;
                cs.Set(bounds);
                cs.SetShaderResource(0, vertices);
                cs.SetShaderResource(1, faces);
                cs.SetUnorderedAccessView(0, Parts.Uav);
                dc.Dispatch(Math.Min(count, 65535), 1 + (count - 1) / 65535, 1);
            }
            finally { dc.PopState(); }
            if (IndexedVisibilityPass.CpuCommands)
            {
                // The macOS command producer only needs new bounds when the source mesh changes.
                var description = Parts.Buffer!.Description;
                description.Usage = ResourceUsage.Staging;
                description.BindFlags = BindFlags.None;
                description.CpuAccessFlags = CpuAccessFlags.Read;
                description.OptionFlags = ResourceOptionFlags.None;
                using var staging = new Buffer(device, description);
                dc.CopyResource(Parts.Buffer, staging);
                var mapped = dc.MapSubresource(staging, 0, MapMode.Read, MapFlags.None);
                try
                {
                    Array.Resize(ref CpuParts, count);
                    GraphicsUtilities.Read(mapped.DataPointer, CpuParts, 0, count);
                }
                finally { dc.UnmapSubresource(staging, 0); }
            }
            _vertices = vertices;
            _faces = faces;
            _version = version;
            _objectCount = objectCount;
        }

        public void Dispose()
        {
            Parts.Dispose();
            Indices?.Dispose();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (!disposing) return;
        foreach (var tier in _tiers) tier.Dispose();
        _pass.Dispose();
    }

    IStatusProvider.StatusLevel IStatusProvider.GetStatusLevel() => _warning == null ? IStatusProvider.StatusLevel.Success : IStatusProvider.StatusLevel.Warning;
    string? IStatusProvider.GetStatusMessage() => _warning;
}
