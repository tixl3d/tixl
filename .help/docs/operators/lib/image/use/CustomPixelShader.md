# CustomPixelShader

*in [Lib.image.use](README.md)*

Computes the color of every pixel of a texture from a short HLSL code fragment.

The code is the body of a pixel shader that sets the result color `c` (float4). Prepared variables include `uv`, `PixelCoord` and the images ImageA and ImageB; helpers like SampleGradient(f) and Biased(f) connect the code to the Gradient and GainAndBias parameters. Explore the presets for examples.

Full documentation: https://help.tixl.app/advanced/UsingCustomShaders/

AKA: shader, hlsl, glsl, code, shadertoy

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **ImageA** (Texture2D) | — |
| **ImageB** (Texture2D) | — |
| **Offset** (Vector2) | — |
| **A** (Single) | Generic float parameter available in the shader code as A. |
| **B** (Single) | Generic float parameter available in the shader code as B. |
| **C** (Single) | Generic float parameter available in the shader code as C. |
| **D** (Single) | Generic float parameter available in the shader code as D. |
| **GainAndBias** (Vector2) | — |
| **Gradient** (Gradient) | — |
| **ShaderCode** (String) | Body of the pixel shader. Must assign the result color to c. |
| **AdditionalCode** (String) | Code inserted before the shader function, e.g. helper functions or resource declarations. |
| **TemplateFile** (String) | — |
| **Resolution** (Int2) | — |
| **TextureFormat** (Format) | — |
| **GenerateMips** (Boolean) | — |
| **Clear** (Boolean) | Clears the render target before drawing. If disabled, the result is blended on top of the previous content. |
| **ShaderResources** (ShaderResourceView) | Additional texture inputs, e.g. from [SrvFromTexture2d]. They must be declared in AdditionalCode, for example:<br/><br/>`Texture2D<float4> Image3 : register(t2);` |
| **ConstantBuffers** (Buffer) | Additional constant buffers, e.g. from [FloatsToBuffer]. They must be declared in AdditionalCode, for example:<br/><br/>`cbuffer AdditionalIntParams: register(b2) { int Index; }`<br/><br/>`cbuffer AdditionalFloatParams: register(b3) { float4 Color; }` |
| **CustomSampler** (SamplerState) | Custom sampler states from [SamplerState]. The first one is available in the template as CustomSampler; further samplers must be declared in AdditionalCode, for example:<br/><br/>`sampler Sampler2 : register(s2);` |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |
| **ShaderCode_** | System.String |

