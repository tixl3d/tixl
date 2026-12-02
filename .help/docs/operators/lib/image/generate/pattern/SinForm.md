# SinForm

*in [Lib.image.generate.pattern](README.md)*

Generates sine curves with adjustable copies, offsets and line widths.

Check the presets for different patterns.

AKA: wave, sine, lines, oscillator

See also: [ZollnerPattern], [FraserGrid], [Raster], [CheckerBoard], [RyojiPattern1], [RyojiPattern2]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D) | Optional background image. |
| **Fill** (Vector4) | Color of the curves. |
| **Background** (Vector4) | — |
| **LineWidth** (Single) | — |
| **Fade** (Single) | Softness of the line edges. |
| **Size** (Vector2) | Scales the curve horizontally (wavelength) and vertically (amplitude). |
| **Offset** (Vector2) | Moves the curve. |
| **Rotate** (Single) | — |
| **Copies** (Single) | Number of duplicated curves. |
| **OffsetCopies** (Vector2) | Offset between the duplicated curves. |
| **Resolution** (Int2) | — |
| **TextureFormat** (Format) | — |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

