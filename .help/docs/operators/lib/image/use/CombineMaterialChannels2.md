# CombineMaterialChannels2

*in [Lib.image.use](README.md)*

Combines selected channels of up to three images into a single texture for PBR materials with [SetMaterial].

This is an older, more generic version of [CombineMaterialChannels]. If no normal map is available, [NormalMap] can generate one.

AKA: pbr, orm, roughness, metallic, occlusion

See also: [CombineMaterialChannels], [Combine3Images]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **ImageA** (Texture2D Required) | — |
| **ColorA** (Vector4) | — |
| **ImageB** (Texture2D Required) | — |
| **ColorB** (Vector4) | — |
| **ImageC** (Texture2D Required) | — |
| **ColorC** (Vector4) | — |
| **SelectChannel_R** (Int32) | — |
| **SelectChannel_G** (Int32) | — |
| **SelectChannel_B** (Int32) | — |
| **SelectAlphaChannel** (Int32) | — |
| **GenerateMips** (Boolean) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

