# BubbleZoom

*in [Lib.image.fx.distort](README.md)*

Magnifies a circular region of the image with a smooth edge.

AKA: bulge, fisheye, magnifier, lens, loupe

See also: [PolarCoordinates], [Displace]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D) | — |
| **Center** (Vector2) | — |
| **Magnify** (Single) | Zoom factor inside the circle. 1 = no zoom, values below 1 shrink the image. |
| **Feather** (Single) | Width of the transition between the zoomed inside and the original outside. |
| **FeatherGradient** (Gradient) | Colors blended over the transition zone using their alpha. Left is the inside. |
| **Radius** (Single) | — |
| **FlipEffect** (Single) | Blends between zooming inside (0) and outside (1) the circle. |
| **GainAndBias** (Vector2) | Shapes the falloff across the feather zone. |
| **Resolution** (Int2) | — |
| **Bias** (Single) | Not used anymore. |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

