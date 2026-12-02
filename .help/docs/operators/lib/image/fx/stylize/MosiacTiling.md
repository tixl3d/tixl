# MosiacTiling

*in [Lib.image.fx.stylize](README.md)*

Subdivides the incoming image into recursive square tiles, with smaller tiles where the image has more detail.

This looks like the resolution of the image is reduced adaptively, also known as pixelate.

Check out the presets for an overview.

AKA: pixelate, mosaic, lowres, pixelart, quadtree

See also: [Pixelate], [VoronoiCells], [SubdivisionStretch], [HoneyCombTiles], [Dither], [AsciiRender]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D Required) | — |
| **FxTextures** (Texture2D) | Image whose color differences decide where tiles are subdivided. |
| **Center** (Vector2) | Shifts the position of the effect over the input image |
| **Stretch** (Vector2) | Currently ignored. |
| **Size** (Single) | Size of the largest tiles. |
| **SubdivisionThreshold** (Single) | Tiles are subdivided further while the color difference within them is above this value. |
| **MaxSubdivisions** (Int32) | Maximum number of subdivision levels. |
| **Randomize** (Single) | Randomly offsets the subdivision threshold per tile. |
| **Padding** (Single) | Defines the thickness of the lines between the tiles |
| **Feather** (Single) | Defines the sharpness of the lines between the tiles |
| **GapColor** (Vector4) | Defines the color and alpha of the lines between the tiles |
| **MixOriginal** (Single) | Multiplies the color of the original image with the result |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

