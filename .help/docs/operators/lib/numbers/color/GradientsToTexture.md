# GradientsToTexture

*in [Lib.numbers.color](README.md)*

Renders one or more gradients into a texture.

Each gradient becomes one row (Horizontal) or one column (Vertical) of the texture.

See also: [SampleGradient], [BuildGradient]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Gradients** (Gradient) | — |
| **Resolution** (Int32) | Texture size in pixels along the gradient. |
| **Direction** (Int32) | — |

## Outputs
| Name | Type |
|---|---|
| **GradientsTexture** | T3.Core.DataTypes.Texture2D |

