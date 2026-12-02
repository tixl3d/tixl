#nullable enable
using T3.Graphics.Compat;

namespace Lib.Utils;

// The material graph owns shader resources and graphics state. Only its final
// mesh draw consumes this batch, scoped to that operator instance.
internal interface IVisibilityMeshDraw
{
    InputSlot<MeshBuffers> Geometry { get; }
    InputSlot<bool> DepthTest { get; }
    Slot<Command> DrawCommand { get; }
    VertexShader? GetIndexedShader(EvaluationContext context);
    IndexedMeshBatch? Batch { get; set; }
}

internal readonly record struct IndexedMeshBatch(VertexShader Shader, Buffer Indices, int IndexOffset, Buffer Arguments, int Count, int SourceTriangles, int BaselineTriangles)
{
    // Stock draws can skip resolving their graph parent outside an indexed material draw.
    [ThreadStatic]
    internal static bool IsMaterialDrawActive;

    public void Submit(DeviceContext context)
    {
        context.PushState(StateGroups.InputAssembler | StateGroups.VertexShader);
        try
        {
            context.InputAssembler.SetIndexBuffer(Indices, Format.R32_UInt, IndexOffset);
            context.VertexShader.Set(Shader);
            context.DrawIndexedInstancedIndirect(Arguments, 0, Count, DeviceContext.DrawIndexedInstancedIndirectArgsStride, SourceTriangles, BaselineTriangles);
        }
        finally
        {
            context.PopState();
        }
    }
}
