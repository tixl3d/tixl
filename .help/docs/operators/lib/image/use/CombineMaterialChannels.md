# CombineMaterialChannels

*in [Lib.image.use](README.md)*

Combines roughness, metallic and ambient occlusion maps into a single texture for PBR materials with [SetMaterial].

The maps are typically loaded with [LoadImage]. If no normal map is available, [NormalMap] can generate one.

AKA: pbr, orm, roughness, metallic, occlusion

See also: [CombineMaterialChannels2], [SetMaterial]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Roughness** (Texture2D Required) | Roughness map, e.g. from a [LoadImage]. |
| **Metallic** (Texture2D Required) | Metallic map, e.g. from a [LoadImage]. |
| **Occlusion** (Texture2D Relevant) | Ambient occlusion map, e.g. from a [LoadImage]. |
| **Resolution** (Int2) | Overrides the resolution of the input images. |
| **GenerateMips** (Boolean) | Generates mipmaps, which improve quality when the texture is seen from different distances and angles. |
| **RemapRoughness** (Curve) | Curve that remaps the values of the roughness map.<br/><br/>Tips:<br/>- Alt + click on the curve adds points; right-click a point for more options like interpolation. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

