# NGonGradient

*in [Lib.image.generate.basic](README.md)*

Renders a gradient based on the distance to a regular polygon shape.

AKA: polygon, star, hexagon, gradient

See also: [NGon], [RadialGradient], [LinearGradient], [Rings]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Position** (Vector2) | X/Y position, in relative units. |
| **Sides** (Single) | — |
| **Radius** (Single) | — |
| **Curvature** (Single) | Defines if the outer line is convex or concave and can also invert the shape |
| **Roundness** (Single) | Defines how round / sharp the corners are |
| **Blades** (Single) | Offsets every second edge to create sharp corners |
| **Rotate** (Single) | Rotates the object around its center |
| **Gradient** (Gradient) | — |
| **Width** (Single) | Size of the gradient. |
| **Offset** (Single) | Offsets the gradient inward / outward |
| **PingPong** (Boolean) | Mirrors the gradient inward |
| **Repeat** (Boolean) | Repeats the gradient outward. |
| **GainAndBias** (Vector2) | Applies gain and bias to the gradient position. |
| **BlendMode** (Int32) | Blend mode used to combine the gradient with the connected Image. Ignored without an Image. |
| **Resolution** (Int2) | Output resolution in pixels. Set to 0 for dynamic resolution. |
| **Image** (Texture2D) | Optional background image. Defines the resolution if connected. |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

