#include "shared/point.hlsl"
#include "shared/quat-functions.hlsl"
#include "shared/point-light.hlsl"
#include "shared/pbr.hlsl"

StructuredBuffer<PbrVertex> MeshVertices : register(t0);
StructuredBuffer<uint3> Faces : register(t1);
struct Part { float3 lower; uint firstIndex; float3 upper; uint indexCount; };
RWStructuredBuffer<Part> Parts : register(u0);
groupshared float3 lower[64];
groupshared float3 upper[64];

void reduceBounds(uint part, uint first, uint count, uint lane)
{
    float3 lo = 1e30, hi = -1e30;
    for (uint face = lane; face < count; face += 64)
    {
        uint3 triangle = Faces[first + face];
        float3 a = MeshVertices[triangle.x].Position;
        float3 b = MeshVertices[triangle.y].Position;
        float3 c = MeshVertices[triangle.z].Position;
        lo = min(lo, min(a, min(b,c)));
        hi = max(hi, max(a, max(b,c)));
    }
    lower[lane] = lo;
    upper[lane] = hi;
    GroupMemoryBarrierWithGroupSync();
    for (uint step = 32; step > 0; step >>= 1)
    {
        if (lane < step)
        {
            lower[lane] = min(lower[lane], lower[lane + step]);
            upper[lane] = max(upper[lane], upper[lane + step]);
        }
        GroupMemoryBarrierWithGroupSync();
    }
    if (lane == 0)
    {
        Part result;
        result.lower = lower[0];
        result.upper = upper[0];
        result.firstIndex = first * 3;
        result.indexCount = count * 3;
        Parts[part] = result;
    }
}

[numthreads(64,1,1)]
void buildBounds(uint3 group : SV_GroupID, uint lane : SV_GroupIndex)
{
    uint faceCount, stride;
    Faces.GetDimensions(faceCount, stride);
    uint part = group.x + group.y * 65535;
    uint first = part * 64;
    if (first < faceCount)
        reduceBounds(part, first, min(64u, faceCount - first), lane);
}

[numthreads(64,1,1)]
void buildObjectBounds(uint3 group : SV_GroupID, uint lane : SV_GroupIndex)
{
    uint faceCount, objectCount, stride;
    Faces.GetDimensions(faceCount, stride);
    Parts.GetDimensions(objectCount, stride);
    uint part = group.x + group.y * 65535;
    uint count = faceCount / objectCount;
    if (part < objectCount)
        reduceBounds(part, part * count, count, lane);
}

cbuffer Transform : register(b0) { float4 ObjectToClipRows[4]; };
StructuredBuffer<PbrVertex> DrawVertices : register(t4);
struct Varyings { float4 position : SV_Position; float4 color : COLOR0; };

Varyings vsMesh(uint id : SV_VertexID)
{
    PbrVertex v = DrawVertices[id];
    float3 p = v.Position;
    Varyings o;
    o.position = p.x * ObjectToClipRows[0] + p.y * ObjectToClipRows[1]
               + p.z * ObjectToClipRows[2] + ObjectToClipRows[3];
    o.color = float4(v.ColorRGB, 1);
    return o;
}

float4 psMain(Varyings input) : SV_Target { return input.color; }
