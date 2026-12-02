# ChromaBlur

*in [Lib.image.fx.blur](README.md)*

Blurs only the colors of an image while keeping the lightness sharp.

The image is converted to Lab color space, the a and b channels are blurred with [FastBlur] and combined with the original lightness. This can be useful to reduce chroma noise or chromatic aberration artifacts. The output alpha is always 1.

See also: [FastBlur], [Blur]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **ImageA** (Texture2D) | — |
| **BlurLevels** (Int32) | Number of [FastBlur] levels. Higher values blur the colors more. |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

