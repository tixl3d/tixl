# BoundingBoxPoints

*in [Lib.point.generate](README.md)*

Computes the axis-aligned bounding box of the connected points and outputs it as a single point.

The resulting point is located at the center of the box and its Scale is set to the size of the box. Points with NaN positions are ignored.

To access the values on the CPU, use [ReadPointsFromGpu] with [GetPointDataFromList].

See also: [BoundPoints]

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.BufferWithViews |

