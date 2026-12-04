# MunchingSquares2

*in [Lib.image.generate](README.md)*

Generates a "munching squares" bit pattern by combining the integer X and Y cell coordinates with bitwise operations.

The image is divided into square cells; each cell becomes ShadowColor or HighlightColor depending on the selected Method and Iterations value. A connected Image modulates the iteration count per cell by its brightness and is blended with the pattern.

AKA: bitfield, xor, munching

See also: [RyojiPattern2], [CheckerBoard]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D Required) | — |
| **ShadowColor** (Vector4) | — |
| **HighlightColor** (Vector4) | — |
| **Method** (Int32) | The bitwise formula that combines the X and Y cell coordinates. Classic is (X xor Y) and Iterations. |
| **GrayScaleWeights** (Vector4) | Per-channel weights applied to the Image color before averaging RGB into a brightness value. |
| **GainAndBias** (Vector2) | — |
| **Scale** (Single) | Size of a cell in pixels. |
| **Stretch** (Vector2) | — |
| **Offset** (Vector2) | Shifts the pattern in cells. |
| **BlendMethod** (Int32) | Blend mode used to combine the pattern with the connected Image. Ignored without an Image. |
| **Iterations** (Int32) | The bit mask that is combined with the cell coordinates. Animating it produces the classic munching effect. |
| **IterationFx** (Single) | Adds the brightness of the connected Image (after GrayScaleWeights and GainAndBias) multiplied by this factor to Iterations for each cell. |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

