#define TIXL_CUSTOM_IMAGE_HEADER_ONLY
#include "img/use/CustomImageShader-template.hlsl"

#define gl_FragColor c
float4 texture2D(Texture2D<float4> image, float2 uv) { return image.Sample(Sampler, uv); }
float4 texture(Texture2D<float4> image, float2 uv) { return image.Sample(Sampler, uv); }

/*{defines}*/

float4 psMain(vsOutput input) : SV_TARGET
{
    float width, height;
    ImageA.GetDimensions(width, height);
    float4 c = float4(1, 1, 1, 1);
    float2 uv = input.texCoord;
    int2 TargetSize = int2(TargetWidth, TargetHeight);
    int2 PixelCoord = int2(round(uv * TargetSize - .25));

    {
/*{method}*/
    }

    return c;
}
