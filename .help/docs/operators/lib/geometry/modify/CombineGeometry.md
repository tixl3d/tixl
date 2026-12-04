# CombineGeometry

*in [Lib.geometry.modify](README.md)*

Appends several geometries into one, keeping their curves, polygons and attributes.

Each input keeps its parts; an input without parts becomes a single part. Part ids and seed indices are renumbered in order. Attributes that only some inputs have are zero on the others. Overlapping shapes are not merged: use [MergeCurves] for that.

AKA: merge, append, join, combine, group

Tips
- [NGonCurves] (triangle) + [NGonCurves] (stretched square) -> CombineGeometry -> [MergeCurves] -> [FillCurves] gives a flat arrow.

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Geometry |

