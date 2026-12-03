#define TIXL_GLSL 1

#include "img/use/CustomImageShader-common.hlsl"

// GLSL spellings of the output and the common sampling calls.
#define gl_FragColor c

float4 texture2D(Texture2D<float4> texture, float2 uv) { return texture.Sample(Sampler, uv); }
float4 texture(Texture2D<float4> texture, float2 uv) { return texture.Sample(Sampler, uv); }

//- DEFINES ------------------------------------
/*{defines}*/
//----------------------------------------------

float4 psMain(vsOutput input) : SV_TARGET
{

    float width, height;
    ImageA.GetDimensions(width, height);
    float4 c=float4(1,1,1,1);
   
    float2 uv = input.texCoord;
    int2 TargetSize=int2(TargetWidth,TargetHeight);
    int2 PixelCoord=int2(round(uv*TargetSize-.25));
    
{
//- METHOD -------------------------------------
/*{method}*/
//----------------------------------------------
}

    return c;
}
