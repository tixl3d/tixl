#nullable enable
using System;

namespace T3.Core.DataTypes;

/// <summary>
/// Combines buffers required for mesh rendering
/// </summary>
/// <remarks>
/// Besides the vertices, faces and chunk definitions a mesh can carry optional side buffers, like a rendered
/// <see cref="Texture2D"/> carries its <see cref="Texture2D.Bundle"/>. Every mesh input accepts the mesh either way;
/// ops that understand a side buffer read it unless the same data is connected explicitly, and ops that output a
/// new mesh forward the side buffers they don't invalidate. Side buffers are references: <see cref="Dispose"/>
/// leaves them to the op that created them, because several meshes may share them.
/// </remarks>
public class MeshBuffers: IDisposable
{
    public BufferWithViews VertexBuffer = new ();
    public BufferWithViews IndicesBuffer = new ();
    public BufferWithViews ChunkDefsBuffer = new ();

    /// <summary>
    /// Optional face ranges of the geometry parts, parallel to the parts of the Geometry this mesh was compiled from.
    /// Only the face ranges are meaningful: welding may remap vertices. Exporters use them to keep parts apart, e.g.
    /// as separate objects in an .obj file. Ops that rebuild the mesh drop them.
    /// </summary>
    public T3.Core.Rendering.MeshChunkDef[]? PartRanges;

    /// <summary>
    /// Optional <see cref="T3.Core.Rendering.MeshChunkAttributes"/> per chunk, parallel to <see cref="ChunkDefsBuffer"/>.
    /// </summary>
    public BufferWithViews? ChunkAttributesBuffer;

    /// <summary>
    /// Optional joint indices (int4) and weights (float4) per vertex for skinning, in the layout of the skinning
    /// shaders. Only valid for the vertices it was built for: ops that deform or skin the vertices drop it.
    /// </summary>
    public BufferWithViews? SkinWeightsBuffer;

    public override string ToString()
    {
        if(VertexBuffer?.Srv == null || IndicesBuffer?.Srv == null)
            return "Undefined";

        try
        {
            var vertexCount = VertexBuffer?.Srv != null
                                  ? VertexBuffer.Srv.Description.Buffer.ElementCount
                                  : 0;
            var indicesCount = IndicesBuffer?.Srv != null
                                   ? IndicesBuffer.Srv.Description.Buffer.ElementCount
                                   : 0;

            var chunkCount = ChunkDefsBuffer?.Srv != null
                                 ? ChunkDefsBuffer.Srv.Description.Buffer.ElementCount
                                 : 0;
            var chunks = chunkCount > 0 ? $" {chunkCount} chunks" : string.Empty;
            var attributes = ChunkAttributesBuffer?.Srv != null ? " +attributes" : string.Empty;
            var skin = SkinWeightsBuffer?.Srv != null ? " +skin" : string.Empty;
            return $"{vertexCount} vertices {indicesCount} faces{chunks}{attributes}{skin}";
        }
        catch
        {
            return "???";
        }
    }

    public int FaceCount =>
        IndicesBuffer?.Srv != null
            ? IndicesBuffer.Srv.Description.Buffer.ElementCount
            : 0;

    public void Dispose()
    {
        VertexBuffer?.Dispose();
        IndicesBuffer?.Dispose();
        ChunkDefsBuffer?.Dispose();
    }
}