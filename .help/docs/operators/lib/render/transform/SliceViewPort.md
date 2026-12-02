# SliceViewPort

*in [Lib.render.transform](README.md)*

Limits rendering of the connected subgraph to one cell of a grid by adjusting the viewport and projection matrix.

In the simplest form this can be used to limit rendering to a letterbox format (i.e. with black bars on top and bottom). Combined with [Loop] and the Count output, it can render a grid of views, e.g. for multi-screen setups or contact sheets.

AKA: viewport, split, tile, multiview, letterbox

See also: [Loop], [ShiftCamera]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **SubGraph** (Command Required) | The subgraph to render into the cell. |
| **CellIndex** (Int32 Required) | Index of the cell to render into, counted row by row. Wraps around the number of cells. |
| **CellCounts** (Int2) | Number of columns and rows of the grid. |
| **Stretch** (Vector2) | Size of the viewport relative to the cell. Values below 1 leave a border around each cell. |
| **Mode** (Int32) | RepeatView = Each cell shows the complete view<br/>SliceView = Each cell shows its part of the full view, so all cells together form one image<br/>FitProjection = Like SliceView, but the view is fitted to the cell aspect instead of cropped |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |
| **Count** | System.Int32 |

