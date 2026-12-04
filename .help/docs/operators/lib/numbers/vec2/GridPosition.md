# GridPosition

*in [Lib.numbers.vec2](README.md)*

Converts an index into the position and size of a cell in a grid, for placing [Layer2d] elements.

Cells are filled row by row from the top left. Position is the cell center in [Layer2d] coordinates and takes the aspect ratio of the requested resolution into account. Size is 1/columns and 1/rows.

This can be helpful for procedural graphical designs.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **A** (Vector2) | — |
| **RasterSize** (Int2) | Number of columns (X) and rows (Y). |
| **Index** (Int32 Required) | — |

## Outputs
| Name | Type |
|---|---|
| **Position** | System.Numerics.Vector2 |
| **Size** | System.Numerics.Vector2 |

