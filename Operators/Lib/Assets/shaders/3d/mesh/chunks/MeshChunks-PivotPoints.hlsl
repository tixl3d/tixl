// One point per chunk at the chunk's pivot, so a mesh's chunks can be drawn where they came from without a
// separate point list. F1 and F2 come from the chunk attributes, as on the points [GeometryToMeshChunks] outputs.

#include "shared/point.hlsl"
#include "shared/mesh-chunks.hlsl"

cbuffer Params : register(b0)
{
    int ChunkCount;
    int AttributeCount; // 0 without chunk attributes
};

StructuredBuffer<MeshChunkAttributes> ChunkAttributes : register(t0);
RWStructuredBuffer<Point> Points : register(u0);

[numthreads(64, 1, 1)]
void main(uint3 threadId : SV_DispatchThreadID)
{
    uint chunkIndex = threadId.x;
    if (chunkIndex >= (uint)ChunkCount)
        return;

    MeshChunkAttributes attributes = GetChunkAttributesOrDefault(ChunkAttributes, AttributeCount, (int)chunkIndex);

    Point p;
    p.Position = attributes.Pivot;
    p.FX1 = attributes.F1;
    p.Rotation = float4(0, 0, 0, 1);
    p.Color = 1;
    p.Scale = 1;
    p.FX2 = attributes.F2;
    Points[chunkIndex] = p;
}
