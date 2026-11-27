// Chunk data of a MeshBuffers, mirroring T3.Core.Rendering.MeshChunkDef and MeshChunkAttributes.

struct ChunkDef
{
    int StartFaceIndex;
    int FaceCount;
    int StartVertexIndex;
    int VertexCount;
};

struct MeshChunkAttributes
{
    float3 Pivot;
    int MaterialIndex;
    float4 Color;
    float BoundingRadius;
    int SeedIndex;
    float F1;
    float F2;
};

/** The chunk a point places: ChunkIndices repeated over the points, or point n places chunk n without them. */
int GetChunkIndexForPoint(uint pointIndex, StructuredBuffer<int> chunkIndices, int chunkIndexCount, int chunkCount)
{
    int chunk = chunkIndexCount > 0 ? chunkIndices[pointIndex % (uint)chunkIndexCount] : (int)pointIndex;
    return ((chunk % chunkCount) + chunkCount) % chunkCount;
}

/**
 * The attributes of a chunk, or neutral ones when the mesh has none. The count must come from the CPU: Vulkan binds a
 * zeroed placeholder buffer to an empty slot, so GetDimensions would report entries that don't exist.
 */
MeshChunkAttributes GetChunkAttributesOrDefault(StructuredBuffer<MeshChunkAttributes> attributes, int attributeCount, int chunkIndex)
{
    if (chunkIndex >= 0 && chunkIndex < attributeCount)
        return attributes[chunkIndex];

    MeshChunkAttributes neutral = (MeshChunkAttributes)0;
    neutral.MaterialIndex = -1;
    neutral.Color = 1;
    neutral.SeedIndex = chunkIndex;
    neutral.F1 = 1;
    neutral.F2 = chunkIndex;
    return neutral;
}
