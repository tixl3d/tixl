# CurvesToCPoints

*in [Lib.geometry.convert](README.md)*

Flattens curves into a CPU point list, one polyline per contour, separated by separator points.

This is the bridge from curve geometry to the CPoints ops, e.g. [TransformCPoints] or [RepeatAtCPoints]; upload the result with [UploadToGpu]. To draw the curves directly, use [CurvesToPoints], which outputs GPU points. Tolerance is the maximum distance between the polyline and the true curve. A Color attribute on the part or contour domain lands in the point color; By default F1 is 1 and F2 carries the part index; Set F1 To and Set F2 To can fill them with an index, the normalized position along the curve or a float or int attribute instead, e.g. the SliceIndex of [SliceGeometryToCurves]. Each point is rotated so its Z axis points away from the filled area (holes point inward), its Y axis along the curve plane's normal and its X axis along the contour, ready for [DrawRibbons], oriented sprites or instancing. CloseLoops repeats the first point of closed contours so line strips close.

AKA: flatten curves, curve to line, outline points, CurvesToPoints

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Curves** (Geometry Required) | — |
| **Tolerance** (Single) | Maximum distance between the polyline and the true curve. Smaller values give more points. |
| **CloseLoops** (Boolean) | Repeats the first point of closed contours so line strips are closed. |
| **Sampling** (Int32) | Flattened samples each curve into a polyline for drawing lines. Points emits only the curves' own points, without separators, e.g. to mark or instance on them. AllPoints outputs every point of the geometry once, also points without primitives, e.g. a selection of points. |
| **PolygonEdges** (Int32) | Also outputs the edges of polygons as two-point lines, after the curves: All for every edge, Sharp only for open borders and edges whose faces meet at more than SharpAngle, e.g. the outline of extruded text without the lines across its caps. |
| **SharpAngle** (Single) | For PolygonEdges Sharp: faces meeting at a larger angle (degrees) get their shared edge drawn. |
| **SetF1To** (String) | What F1 of each point gets. <Default> keeps 1. <Index> counts the points along each curve, <NormalizedIndex> runs from 0 to 1 by point count and <NormalizedLength> from 0 to 1 by distance along the curve, e.g. to taper lines in [DrawLines]. <CurveIndex> and <PartIndex> number the curves and parts. Any float or int attribute can be picked too: point and vertex values are interpolated along the curve, primitive and part values fill the whole curve. |
| **SetF2To** (String) | What F2 of each point gets. <Default> keeps the part index (the curve index without parts). The other options work as for Set F1 To. |

## Outputs
| Name | Type |
|---|---|
| **Points** | T3.Core.DataTypes.StructuredList |

