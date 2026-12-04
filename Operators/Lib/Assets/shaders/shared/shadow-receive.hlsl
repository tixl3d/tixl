// Receives the shadow of an enclosing [SetShadow]. Include it before "shared/pbr-render.hlsl", after declaring
// cbuffer ShadowParams (layout of ShadowSettings.ShadowParameters), Texture2D<float> ShadowMap and ClampedSampler.

/** 1 where the light reaches the surface, 0 in shadow, filtered over 3x3 shadow map texels. */
float ComputeShadowLight(float3 worldPosition, float3 normal)
{
    // A texel covers more of the surface further from a perspective light, so the offset grows with the distance (w).
    float texelWorldSize = mul(float4(worldPosition, 1), WorldToLightClipSpace).w * ShadowTexelSizePerW;
    float4 posInLightClipSpace = mul(float4(worldPosition + normal * ShadowNormalOffset * texelWorldSize, 1), WorldToLightClipSpace);
    float3 shadowCoord = posInLightClipSpace.xyz / posInLightClipSpace.w;
    float2 offsetFromAxis = shadowCoord.xy * ShadowTanHalfFieldOfView;
    shadowCoord.xy = shadowCoord.xy * float2(0.5, -0.5) + 0.5;

    // Outside the shadow map nothing is known about occluders.
    if (any(shadowCoord.xy < 0) || any(shadowCoord.xy > 1) || shadowCoord.z > 1)
        return 1;

    uint width, height;
    ShadowMap.GetDimensions(width, height);
    float2 texelSize = 1.0 / float2(width, height);

    float shadowedCount = 0;
    [unroll]
    for (int y = -1; y <= 1; y++)
    {
        [unroll]
        for (int x = -1; x <= 1; x++)
        {
            float occluderDepth = ShadowMap.SampleLevel(ClampedSampler, shadowCoord.xy + float2(x, y) * texelSize, 0);
            shadowedCount += shadowCoord.z > occluderDepth + ShadowBias ? 1 : 0;
        }
    }

    // Outside a spot light's cone its light doesn't reach the surface, so its shadow doesn't either. Same fade as
    // EvaluateLight(), with the angle taken from the shadow camera, which looks along the cone's axis.
    float cosAngleToAxis = rsqrt(1 + dot(offsetFromAxis, offsetFromAxis));
    float cone = smoothstep(ShadowSpotCosOuter, max(ShadowSpotCosInner, ShadowSpotCosOuter + 1e-4), cosAngleToAxis);
    return 1 - shadowedCount / 9 * cone;
}

float3 ApplyShadow(float3 litColor)
{
    if (ShadowColor.a <= 0)
        return litColor;

    float light = ComputeShadowLight(frag.worldPosition, frag.N);
    return lerp(litColor, ShadowColor.rgb, (1 - light) * ShadowColor.a);
}

#define PBR_APPLY_SHADOW(litColor) ApplyShadow(litColor)
