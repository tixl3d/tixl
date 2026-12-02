# Dither

*in [Lib.image.fx.stylize](README.md)*

Converts an image to two colors using ordered (Bayer) or random dithering.

The image is divided into cells of Scale pixels. For each cell the brightness is compared against a dither pattern to pick ShadowColor or HighlightColor.

AKA: halftone, bayer, 1bit, retro

See also: [MosiacTiling], [VoronoiCells], [SubdivisionStretch], [HoneyCombTiles], [AsciiRender], [Pixelate]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D Required) | — |
| **ShadowColor** (Vector4) | Color selection for all dark pixels. |
| **HighlightColor** (Vector4) | Color selection for all bright pixels. |
| **Method** (Int32) | FloydSteinberg: Uses an ordered Bayer matrix pattern (despite the name).<br/>Diffusion: Uses random noise per cell. |
| **GrayScaleWeights** (Vector4) | Currently ignored. The brightness is taken from the red channel. |
| **GainAndBias** (Vector2) | Shapes the brightness before dithering. |
| **Scale** (Single) | Size of the dither cells in pixels. |
| **Offset** (Vector2) | Shifts the dither grid in cells. |
| **BlendMethod** (Int32) | How the dithered colors are blended onto the original image. |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

