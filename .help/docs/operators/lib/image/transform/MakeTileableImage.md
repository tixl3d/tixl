# MakeTileableImage

*in [Lib.image.transform](README.md)*

Makes an image tileable by blending its edges with the opposite side using a linear falloff.

This allows repeating an imported or generated texture without obviously visible borders.

AKA: seamless, tile, wrap

See also: [MakeTileableImageAdvanced], [TileableNoise], [TransformImage]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **ImageA** (Texture2D) | — |
| **EdgeFallOff** (Single) | Size of the blended transition at the edges. |
| **TilingMode** (Int32) | 0: no tiling<br/>1: horizontal tiling only<br/>2: vertical tiling only<br/>3: horizontal and vertical tiling |
| **IsEnabled** (Boolean) | — |

## Outputs
| Name | Type |
|---|---|
| **Selected** | T3.Core.DataTypes.Texture2D |

