# FilterPoints

*in [Lib.point.modify](README.md)*

Picks a subset of points based on start index, step and count or percentage.

Can be used to reduce the overall amount of points to increase performance.

See also: [ClearSomePoints], [DrawPoints], [MeshFacesPoints], [MeshVerticesToPoints]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Points** (BufferWithViews Required) | — |
| **Count** (Int32) | Number of points in the result. Ignored while Percentage is 0 or larger. |
| **Percentage** (Single) | Fraction of the incoming points to keep. When 0 or larger it replaces Count; 1 keeps all points, -1 disables it. |
| **StartIndex** (Int32) | Index of the first picked point. |
| **Step** (Single) | Distance in indices between picked points. |
| **ScatterSelect** (Single) | Randomly offsets the picked indices. |
| **Seed** (Int32) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.BufferWithViews |

