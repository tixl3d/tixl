# SetMaterial

*in [Lib.render.shading](README.md)*

Sets the physically based rendering (PBR) material for the connected subgraph, used by [DrawMesh], [DrawScene] and other PBR draw operators.

Each material property can be controlled by a value and/or a texture, e.g. from [LoadImage]. Colors are multiplied with their textures, so for an emissive texture to be visible, EmissiveColor must not be black. Roughness and Metal are added to the values of the RoughnessMetallicOcclusionMap. The roughness rendering requires an environment set by [SetEnvironment]; without it a predefined default environment is used.

The Reference output can be used with [UseMaterial] or [DefineMaterials].

AKA: pbr, shader, surface, texture

Tips:
- Use [CombineMaterialChannels] to combine roughness, metallic and occlusion textures into a single texture.
- If no normal map is available, [NormalMap] can be used to generate one.

See also: [UseMaterial], [DefineMaterials], [SetEnvironment]

Also check out the [HowToDrawThings] tutorial.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **SubTree** (Command Required) | — |
| **BaseColor** (Vector4) | Multiplied with the BaseColorMap. |
| **BaseColorMap** (Texture2D) | Base color (albedo) texture, e.g. from [LoadImage]. |
| **EmissiveColor** (Vector4) | Color and brightness of the light emitted by the surface. Multiplied with the EmissiveColorMap.<br/><br/>Emissive materials do not illuminate other objects; scenes are lit with [SetEnvironment] and [PointLight]. |
| **EmissiveColorMap** (Texture2D) | Emissive texture. EmissiveColor must not be black for it to be visible. |
| **Specular** (Single) | Intensity of the highlights of light sources. |
| **Roughness** (Single) | Defines how much reflections and highlights are blurred. Added to the red channel of the RoughnessMetallicOcclusionMap. |
| **Metal** (Single) | Defines how metallic the surface reacts to light and reflects the environment. Added to the green channel of the RoughnessMetallicOcclusionMap.<br/><br/>A value of 1 can create a look similar to chrome. |
| **NormalMap** (Texture2D) | Tangent space normal map texture. |
| **RoughnessMetallicOcclusionMap** (Texture2D) | Texture with roughness in the red, metallic in the green and ambient occlusion in the blue channel. |
| **MaterialId** (String) | Name of the material, used to select it in [DrawScene] when defined with [DefineMaterials]. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |
| **Reference** | T3.Core.Rendering.Material.PbrMaterial |

