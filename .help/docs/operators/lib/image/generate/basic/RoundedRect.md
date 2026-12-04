# RoundedRect

*in [Lib.image.generate.basic](README.md)*

Generates a rectangle with rounded corners and an optional stroke.

It can be customized to create a variety of shapes like squares, pills or circles, similar to [Blob].

AKA: rectangle, square, pill, frame, vignette

See also: [Blob], [NGon], [BoxGradient], [Rings], [RadialGradient]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D) | Image to use as a background for the shape.<br/>Drawn behind the background color. |
| **Color** (Vector4) | Fill color of the shape. |
| **Background** (Vector4) | Background color of the shape. |
| **Position** (Vector2) | Center position. |
| **Stretch** (Vector2) | Stretches the shape non-uniformly. |
| **Scale** (Single) | Scales the shape uniformly. |
| **Rotate** (Single) | Rotates the shape. |
| **Round** (Single) | Rounds corners of the shape.<br/>A value of 0 will create sharp corners, and 1 will create a pill shape. |
| **StrokeColor** (Vector4) | Color used by the shape stroke. |
| **Stroke** (Single) | Stroke (outline) thickness. |
| **Feather** (Single) | Feather edges to reduce pixel artifacts.<br/>Can also be used to blur the shape.<br/>Set to a negative value to create a vignette. |
| **FeatherBias** (Single) | Weights the feathering towards one edge or the other of the blurred region. |
| **Resolution** (Int2) | Output resolution in pixels. Set to 0 for dynamic resolution. |
| **GenerateMips** (Boolean) | Generates mipmaps (scaled-down versions of the image that improve quality when it is displayed small). Increases memory usage. |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

