#nullable enable
using System.Runtime.InteropServices;
using T3.Graphics.Compat;
using T3.Core.Rendering;

namespace Lib.mesh.draw._;

/// <summary>
/// Writes one point per chunk of a mesh, at the pivot from its chunk attributes (the origin without them). The chunk
/// draws fall back to these points when no points are connected, so every chunk is drawn where it came from.
/// Rebuilt only when the mesh changes.
/// </summary>
[Guid("b2bccbce-8b78-4392-8887-3d2d88077236")]
internal sealed class _MeshChunkPivotPoints : Instance<_MeshChunkPivotPoints>
{
    [Output(Guid = "5556036f-a83b-4dee-9920-4bd41b7b0872")]
    public readonly Slot<BufferWithViews?> Points = new();

    public _MeshChunkPivotPoints()
    {
        Points.UpdateAction = Update;
    }

    private void Update(EvaluationContext context)
    {
        // Read before GetValue, which clears it.
        var meshChanged = Mesh.DirtyFlag.IsDirty;
        var mesh = Mesh.GetValue(context);

        var chunkDefs = mesh?.ChunkDefsBuffer?.Buffer;
        if (chunkDefs == null || chunkDefs.IsDisposed)
        {
            Points.Value = null;
            return;
        }

        var chunkCount = chunkDefs.Description.SizeInBytes / MeshChunkDef.Stride;
        if (chunkCount == 0)
        {
            Points.Value = null;
            return;
        }

        if (meshChanged || chunkCount != _chunkCount || _points.Buffer == null)
        {
            var attributes = mesh!.ChunkAttributesBuffer;
            var attributesSrv = attributes?.Srv is { IsDisposed: false } srv ? srv : null;
            var attributeCount = attributesSrv != null ? attributes!.ElementCount : 0;
            if (!WritePoints(chunkCount, attributesSrv, attributeCount))
            {
                Points.Value = null;
                return;
            }

            _chunkCount = chunkCount;
        }

        Points.Value = _points;
    }

    private bool WritePoints(int chunkCount, ShaderResourceView? attributesSrv, int attributeCount)
    {
        _shaderResource ??= ResourceManager.CreateShaderResource<T3.Core.DataTypes.ComputeShader>(ShaderPath, this, () => "main");
        var shader = _shaderResource.Value;
        if (shader == null)
            return false;

        ResourceManager.SetupStructuredBuffer(chunkCount * Point.Stride, Point.Stride, ref _points.Buffer);
        ResourceManager.CreateStructuredBufferSrv(_points.Buffer, ref _points.Srv);
        ResourceManager.CreateStructuredBufferUav(_points.Buffer, UnorderedAccessViewBufferFlags.None, ref _points.Uav);
        if (_points.Uav == null)
            return false;

        _params = new PivotPointParams { ChunkCount = chunkCount, AttributeCount = attributeCount };
        ResourceManager.SetupConstBuffer(_params, ref _paramsBuffer);

        var deviceContext = ResourceManager.Device.ImmediateContext;
        var csStage = deviceContext.ComputeShader;
        csStage.Set(shader);
        csStage.SetConstantBuffer(0, _paramsBuffer);
        csStage.SetShaderResource(0, attributesSrv);
        csStage.SetUnorderedAccessView(0, _points.Uav);
        deviceContext.Dispatch((chunkCount + ThreadGroupSize - 1) / ThreadGroupSize, 1, 1);

        csStage.SetUnorderedAccessView(0, null);
        csStage.SetShaderResource(0, null);
        csStage.SetConstantBuffer(0, null);
        return true;
    }

    protected override void Dispose(bool isDisposing)
    {
        if (!isDisposing)
            return;

        _points.Dispose();
        _paramsBuffer?.Dispose();
    }

    [StructLayout(LayoutKind.Explicit, Size = 16)]
    private struct PivotPointParams
    {
        [FieldOffset(0)]
        public int ChunkCount;

        [FieldOffset(4)]
        public int AttributeCount;
    }

    private const string ShaderPath = "Lib:shaders/3d/mesh/chunks/MeshChunks-PivotPoints.hlsl";
    private const int ThreadGroupSize = 64;

    private Resource<T3.Core.DataTypes.ComputeShader>? _shaderResource;
    private readonly BufferWithViews _points = new();
    private Buffer? _paramsBuffer;
    private PivotPointParams _params;
    private int _chunkCount = -1;

    [Input(Guid = "dfc516bf-6e17-41f1-9b41-0aa256e9687f")]
    public readonly InputSlot<MeshBuffers> Mesh = new();
}
