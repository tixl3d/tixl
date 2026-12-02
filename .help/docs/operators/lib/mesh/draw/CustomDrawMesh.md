# CustomDrawMesh

*in [Lib.mesh.draw](README.md)*

Draws instances of a mesh at points with a custom HLSL pixel shader fragment.

The ShaderCode is inserted into the pixel shader. Call SetupFrag(pin) to prepare the PBR fragment data and write the final color into `c`, e.g. `c = ComputePbr();`. The parameters A-D, Offset, GainAndBias (via Biased(f)), Gradient (via SampleGradient(f)), Image and the connected Points are available in the code. The template file can be replaced to change the surrounding shader.

See also: [DrawMeshAtPoints], [CustomVertexShader], [CustomFaceShader]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Mesh** (MeshBuffers Required) | — |
| **Offset** (Vector3) | — |
| **A** (Single) | — |
| **B** (Single) | — |
| **C** (Single) | — |
| **D** (Single) | — |
| **GainAndBias** (Vector2) | — |
| **Gradient** (Gradient) | — |
| **ShaderCode** (String) | HLSL code inserted into the pixel shader. It must assign the output color to c. |
| **FragmentField** (ShaderGraphNode) | Optional field whose color is multiplied with each fragment, evaluated at the world position.<br/><br/>Try [SphereSDF] -> [SDFToColor] -> FragmentField. |
| **AdditionalDefines** (String) | — |
| **ShaderTemplatePath** (String) | Path of the HLSL template the shader code is inserted into. |
| **Points** (BufferWithViews) | Each point draws one instance of the mesh, using its position, rotation, scale and color. |
| **Color** (Vector4) | — |
| **AlphaCutOff** (Single) | Fragments with an alpha below this value are discarded. 0 disables alpha testing. |
| **BlendMode** (Int32) | — |
| **FillMode** (Int32) | Solid or wireframe rendering. |
| **Culling** (CullMode) | Which faces are hidden.<br/><br/>None: both sides are drawn.<br/>Front: front faces are hidden, only back faces are visible.<br/>Back: back faces are hidden (default). |
| **Shading** (Int32) | — |
| **SpecularAA** (Single) | Reduces specular aliasing on silhouettes and in high-frequency normal map regions. |
| **EnableZTest** (Boolean) | If enabled, fragments hidden behind already drawn geometry (according to the depth buffer) are discarded. |
| **EnableZWrite** (Boolean) | If enabled, the mesh writes into the depth buffer so it can occlude itself and geometry drawn later. |
| **Filter** (Filter) | Texture filtering mode. |
| **WrapMode** (TextureAddressMode) | How the texture is sampled outside the 0..1 UV range.<br/><br/>Wrap: repeats.<br/>Mirror: repeats mirrored.<br/>Clamp: extends the edge pixels.<br/>Border: uses the sampler border color.<br/>MirrorOnce: mirrors once, then clamps. |
| **UseMaterialId** (String) | Selects a material by name from the materials available in the current context, instead of the active default material. |
| **ShaderDefines** (String) | Additional HLSL code inserted into the generated shader, e.g. #define statements or helper functions. Invalid code breaks rendering. |
| **Image** (Texture2D) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |
| **OutShaderCode** | System.String |

