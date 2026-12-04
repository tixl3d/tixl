# SubdivideLinePoints

*in [Lib.point.generate](README.md)*

Inserts additional points between line points.

See also: [ResampleLinePoints]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Points** (BufferWithViews Required) | — |
| **Count** (Int32) | Number of points inserted between two neighboring points. |
| **ClosedShape** (Boolean) | Also subdivides the segment from the last back to the first point and skips segments touching separators. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.BufferWithViews |

