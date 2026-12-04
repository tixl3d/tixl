# LinearGradient

*in [Lib.image.generate.basic](README.md)*

Renders a linear color ramp defined by a gradient.

This is useful in combination with [Steps].

AKA: ramp, gradient

See also: [RadialGradient], [BoxGradient], [NGonGradient], [Rings]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D) | — |
| **Gradient** (Gradient) | — |
| **Width** (Single) | Length of the gradient. Negative values flip it. |
| **SizeMode** (Int32) | Defines whether Width and Center are measured relative to the image height or width. |
| **Offset** (Single) | — |
| **OffsetMode** (Int32) | — |
| **PingPong** (Boolean) | — |
| **Repeat** (Boolean) | — |
| **Rotate** (Single) | — |
| **Center** (Vector2) | — |
| **GainAndBias** (Vector2) | Applies gain (X) and bias (Y) to the gradient position. |
| **BlendMode** (Int32) | Blend mode used to combine the gradient with the connected Image. Ignored without an Image. |
| **Resolution** (Int2) | — |
| **GenerateMips** (Boolean) | — |
| **TextureFormat** (Format) | — |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

