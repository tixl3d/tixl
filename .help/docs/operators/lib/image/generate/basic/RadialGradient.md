# RadialGradient

*in [Lib.image.generate.basic](README.md)*

Generates a radial gradient around a center point.

AKA: circle, radial, ring, vignette

See also: [LinearGradient], [BoxGradient], [NGonGradient], [Rings], [Blob]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D) | — |
| **Gradient** (Gradient) | — |
| **Width** (Single) | The size of the gradient. Negative values flip it. |
| **Stretch** (Vector2) | Non-uniform scale factor of the gradient. |
| **Offset** (Single) | Offsets the gradient inward or outward. |
| **PingPong** (Boolean) | Mirrors the gradient once. This can be useful for rings. |
| **Repeat** (Boolean) | Repeats the gradient. |
| **Center** (Vector2) | Center of the gradient |
| **PolarOrientation** (Boolean) | Switches to polar coordinates, which creates a star-like gradient around the center. |
| **GainAndBias** (Vector2) | Applies gain and bias to the gradient position before sampling the gradient. |
| **Noise** (Single) | Adds slight noise to reduce color banding. |
| **BlendMode** (Int32) | Blend mode used to combine the gradient with the connected Image. Ignored without an Image. |
| **Resolution** (Int2) | Output resolution in pixels. If 0, the resolution of the connected Image or the requested resolution is used. |
| **TextureFormat** (Format) | — |
| **GenerateMipMaps** (Boolean) | — |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

