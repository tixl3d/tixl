# PairPointsForGridWalkLines

*in [Lib.point.combine](README.md)*

Connects each start point with a target point by a line that walks along the axes of a grid, e.g. for circuit or Manhattan-style connection effects.

Each connection has 11 points and is followed by a separator. Draw the result with [DrawLines].

See also: [PairPointsForLines], [PairPointsForSplines]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **StartPoints** (BufferWithViews Required) | — |
| **TargetPoints** (BufferWithViews Required) | — |
| **GridSize** (Vector3) | — |
| **GridOffset** (Vector3) | — |
| **RandomizeGrid** (Vector3) | Randomly offsets the intermediate grid positions per connection. |
| **StrokeLength** (Single) | — |
| **Speed** (Single) | — |
| **PhaseOffset** (Single) | — |

## Outputs
| Name | Type |
|---|---|
| **OutBuffer** | T3.Core.DataTypes.BufferWithViews |

