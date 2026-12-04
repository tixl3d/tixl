# SnapToPoints

*in [Lib.point.transform](README.md)*

Moves each point of PointsA towards the point with the same index in PointsB if their distance is below a threshold.

See also: [BlendPoints]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **BlendMode** (Int32) | — |
| **BlendValue** (Single) | — |
| **Distance** (Single) | — |
| **MaxAmount** (Single) | — |
| **PointsA_** (BufferWithViews Required) | — |
| **PointsB_** (BufferWithViews Required) | — |

## Outputs
| Name | Type |
|---|---|
| **OutBuffer** | T3.Core.DataTypes.BufferWithViews |

