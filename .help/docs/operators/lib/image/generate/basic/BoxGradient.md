# BoxGradient

*in [Lib.image.generate.basic](README.md)*

Generates a gradient based on the distance to a rectangle with optionally rounded corners.

The distance is computed with the exact box signed distance function described in Inigo Quilez's "2D distance functions" article.

AKA: sdf, sdbox, rectangle, frame

See also: [RadialGradient], [RoundedRect], [LinearGradient]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D) | — |
| **Rotation** (Single) | — |
| **Center** (Vector2) | — |
| **Size** (Vector2) | — |
| **UniformScale** (Single) | — |
| **CornersRadius** (Vector4) | Corner radii in the order top left, top right, bottom right, bottom left. |
| **Gradient** (Gradient) | — |
| **GradientWidth** (Single) | — |
| **Offset** (Single) | — |
| **PingPong** (Boolean) | — |
| **Repeat** (Boolean) | — |
| **GainAndBias** (Vector2) | — |
| **BlendMode** (Int32) | — |
| **Resolution** (Int2) | — |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

