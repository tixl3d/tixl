# BlendWithMask

*in [Lib.image.use](README.md)*

Blends two images by the brightness of a third mask image.

Black areas of the mask show ImageA, white areas ImageB, and values in between interpolate between the two.

AKA: mask, matte, mix, composite

See also: [BlendImages], [Blend], [Combine3Images]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **ImageA** (Texture2D Required) | — |
| **ColorA** (Vector4) | — |
| **ImageB** (Texture2D Required) | — |
| **ColorB** (Vector4) | — |
| **Mask** (Texture2D Required) | — |
| **Resolution** (Int2) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

