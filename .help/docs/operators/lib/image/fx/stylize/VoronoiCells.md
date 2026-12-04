# VoronoiCells

*in [Lib.image.fx.stylize](README.md)*

Creates a Voronoi cell pattern where each cell is filled with the color of the incoming image at its location.

AKA: voronoi, cells, worley, stainedglass, crystallize

See also: [MosiacTiling], [SubdivisionStretch], [HoneyCombTiles], [Dither], [AsciiRender]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D) | — |
| **EdgeColor** (Vector4) | Color of the edges. |
| **Background** (Vector4) | Multiplied with the cell colors. |
| **Scale** (Single) | Size of the effect. Controls the number of visible cells. |
| **EdgeWidth** (Single) | Thickness of the edges. |
| **Resolution** (Int2) | Overrides the output resolution. |
| **Phase** (Single) | Moves the cell centers. Animate it for wobbling cells. |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

