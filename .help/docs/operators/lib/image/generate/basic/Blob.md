# Blob

*in [Lib.image.generate.basic](README.md)*

Generates ellipses, circles, blobs, vignettes and similar soft shapes.

Unlike [RoundedRect], the shape is based on an ellipse.

AKA: circle, ellipse, vignette, dot, disc

Tips:
- Set Feather to a negative value to create a vignette.
- The background color is still visible on feathered edges, even if it is transparent.

See also: [RoundedRect], [NGon], [Rings], [RadialGradient], [LinearGradient]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D) | Image to use as a background for the blob.<br/>Drawn behind the background color. |
| **Color** (Vector4) | Fill color of the blob. |
| **Background** (Vector4) | Background color of the blob. |
| **BlendMode** (Int32) | Blend mode between the generated blob graphic and the background image, if one is provided. |
| **Scale** (Single) | Scales the blob evenly. |
| **Stretch** (Vector2) | Stretches the blob unevenly. |
| **Rotate** (Single) | Rotation amount in degrees.<br/>Rotation is applied after Stretch and Scale, but before Position. |
| **Feather** (Single) | Feather edges to reduce pixel artifacts.<br/>Can also be used to blur the blob.<br/>Set to a negative value to create a vignette. |
| **FeatherBias** (Single) | Weights the feathering towards one edge or the other of the blurred region. |
| **Position** (Vector2) | X/Y position, in relative units. |
| **GenerateMips** (Boolean) | Generates mipmaps (scaled-down versions of the image that improve quality when it is displayed small). Increases memory usage. |
| **Resolution** (Int2) | Output resolution in pixels. Set to 0 for dynamic resolution. |
| **TextureFormat** (Format) | — |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

