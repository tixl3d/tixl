# DrawConnectionLines

*in [Lib.point.draw](README.md)*

Draws lines between neighboring points, building up a network of connections over time.

On every frame LinesPerStep points are connected to a nearby point found with a spatial hash grid of CellSize. The connections are stored in a ring buffer of StepCount steps, so older connections are replaced over time.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **PointsA_** (BufferWithViews) | — |
| **CellSize** (Single) | — |
| **TestIndex** (Int32) | — |
| **IsEnabled** (Boolean) | — |
| **StepCount** (Int32) | — |
| **LinesPerStep** (Int32) | — |
| **ColorOverLifetime** (Gradient) | — |
| **Color** (Vector4) | — |
| **LineWidth** (Single) | — |
| **ScatterLookUp** (Single) | — |
| **LineGradient** (Gradient) | — |
| **BlendMode** (Int32) | — |
| **EnableZWrite** (Boolean) | — |
| **Reset** (Boolean) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

