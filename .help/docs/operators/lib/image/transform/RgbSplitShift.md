# RgbSplitShift

*in [Lib.image.transform](README.md)*

Splits an image into its red, green and blue channels and shifts them independently.

AKA: rgbsplit, chromatic, glitch, offset

See also: [ChromaticAbberation]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D Required) | — |
| **Center** (Vector2) | Translates only the main image. |
| **R** (Vector2) | Offset of the red channel. |
| **G** (Vector2) | Offset of the green channel. |
| **B** (Vector2) | Offset of the blue channel. |
| **Amount** (Single) | Multiplies the offsets of all channels. |
| **WrapMode** (Int32) | How shifted pixels outside the image are sampled. |
| **FxTexture** (Texture2D Required) | Optional texture that controls the shifting strength per pixel. Can be used for glitch effects. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

