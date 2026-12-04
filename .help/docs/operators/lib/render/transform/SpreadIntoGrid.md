# SpreadIntoGrid

*in [Lib.render.transform](README.md)*

Distributes the connected draw commands into a grid, centered around the origin.

Each connected command is placed in its own grid cell, filled row by row.

AKA: layout, arrange, distribute, tile

See also: [SpreadLayout], [Group]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Commands** (Command Required) | Draw commands to distribute. Each connection gets its own cell. |
| **Spread** (Vector3) | Total size of the grid along each axis. |
| **SpreadScale** (Single) | Uniform factor multiplied with Spread. |
| **GridSize** (Int3) | Number of columns, rows and layers of the grid. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

