# SliceGeometryToCurves

*in [Lib.geometry.convert](README.md)*

Cuts geometry with one or more parallel planes and returns the outlines of the cuts as curves.

Every polygon crossing a plane contributes a line segment; the segments are joined into curves, closed where the surface is closed. Each slice becomes one part with an int SliceIndex attribute (0 for the slice furthest against the normal), so [FilterGeoPartsByIndex] can pick single slices and later operators can tell the slices apart. The curves consist of straight segments and lie in their planes. Seen from the side the normal points to, the outlines of an outward-facing surface run counter-clockwise and the outlines of its holes clockwise. Curves in the input are ignored.

Split vertices (e.g. from [LoadObjGeometry]) are joined at the cut, so a mesh does not need [MergeVertices] first.

AKA: section, cross-section, contour, contour lines, intersect, plane cut, isolines, slicer

Tips
- With the default normal along Z, the slices lie parallel to XY and can be filled with [FillCurves] or extruded with [ExtrudeCurves].
- Increase Slice Count and reduce Spacing for topographic contour lines.
- The operator's status shows how many curves were found and how many of them are closed.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Geometry** (Geometry Required) | Polygons to slice. |
| **Center** (Vector3) | A point on the middle slice plane. |
| **Normal** (Vector3) | Direction perpendicular to the slice planes. Its length is ignored. |
| **SliceCount** (Int32) | Number of parallel slice planes, at least 1. |
| **Spacing** (Single) | Distance between neighbouring slice planes along the normal. The slices are centered on Center. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Geometry |

