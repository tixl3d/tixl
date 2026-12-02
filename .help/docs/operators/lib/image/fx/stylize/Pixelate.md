# Pixelate

*in [Lib.image.fx.stylize](README.md)*

Reduces the image to a grid of uniform tiles, each filled with the color at its center.

Unlike [MosiacTiling], this gives "pixel perfect" control: either define the tile count in X and Y with TileAmount, or set Divisor to derive square tiles from the source resolution. A Shape image can be repeated in every tile.

AKA: pixelate, mosaic, lowres, pixelart, retro, grid

See also: [MosiacTiling], [Dither], [AsciiRender]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D Required) | — |
| **Color** (Vector4) | Multiplied with the result. |
| **Divisor** (Int32) | If greater than 0, the tiles are 2 x Divisor pixels of the source image wide and TileAmount is ignored. |
| **TileAmount** (Int2) | Number of tiles in X and Y. Only used if Divisor is 0. |
| **Shape** (Texture2D) | Image repeated in each tile and multiplied with its color, e.g. a circle for LED looks. |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

