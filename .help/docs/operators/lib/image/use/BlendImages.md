# BlendImages

*in [Lib.image.use](README.md)*

Cross-fades between the connected images using a float index.

A BlendFraction of 1.5 shows an even mix of the second and third image. Images with different resolutions lead to inconsistent results unless an explicit Resolution is set.

AKA: crossfade, mix, fade, dissolve

See also: [Blend], [BlendWithMask], [Combine3Images], [PickTexture]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **BlendFraction** (Single) | Index of the shown image. Fractional values blend between neighboring images. |
| **Input** (Texture2D Required) | — |
| **Resolution** (Int2) | — |

## Outputs
| Name | Type |
|---|---|
| **OutputImage** | T3.Core.DataTypes.Texture2D |

