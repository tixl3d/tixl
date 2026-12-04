# AsciiRender

*in [Lib.image.fx.stylize](README.md)*

Draws the incoming image as text characters, picking a character for each cell by its brightness, similar to "The Matrix".

The characters come from a font atlas image with 16x16 characters that is sorted by brightness. Building this sorting currently only works on Windows.

AKA: ascii, text, matrix, characters, typewriter

Tips:
- Connect [AnimVec2] to Offset for endless scrolling.

See also: [MosiacTiling], [VoronoiCells], [SubdivisionStretch], [HoneyCombTiles], [Dither], [Pixelate]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **ImageA** (Texture2D Required) | — |
| **Fill** (Vector4) | — |
| **Background** (Vector4) | If its alpha is below 1, the original image shows through. |
| **MixInColors** (Single) | Blends the character color from Fill (0) to the color of the image (1). |
| **ScaleFactor** (Single) | — |
| **Offset** (Vector2) | Shifts the grid in cells. |
| **FontCharSize** (Int2) | Size of a character cell in pixels before ScaleFactor. |
| **GainAndBias** (Vector2) | Shapes the brightness before the character is picked. |
| **Randomize** (Single) | Randomly offsets the brightness per cell, which picks different characters. |
| **FontFilePath** (String) | Font atlas image with 16x16 characters in ASCII order. |
| **FilterCharacters** (String) | Only these characters are used. Empty uses all characters of the atlas. |
| **GenerateMips** (Boolean) | — |
| **Resolution** (Int2) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

