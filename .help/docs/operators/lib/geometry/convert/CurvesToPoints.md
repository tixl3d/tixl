# CurvesToPoints

*in [Lib.geometry.convert](README.md)*

Flattens curves into GPU points for drawing lines, one polyline per contour, separated by separator points.

Feed it to [DrawLines], [DrawPoints] or any other point op. It samples like [CurvesToCPoints], which outputs a CPU list instead, and uploads the result like [UploadToGpu]. Tolerance is the maximum distance between the polyline and the true curve. A Color attribute on the part or contour domain lands in the point color; F2 carries the part index. Each point is rotated so its Z axis points away from the filled area (holes point inward), its Y axis along the curve plane's normal and its X axis along the contour, ready for [DrawRibbons], oriented sprites or instancing. CloseLoops repeats the first point of closed contours so line strips close.

AKA: flatten curves, curve to line, outline points, curves to gpu

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Curves** (Geometry Required) | — |
| **Tolerance** (Single) | Maximum distance between the polyline and the true curve. Smaller values give more points. |
| **CloseLoops** (Boolean) | Repeats the first point of closed contours so line strips are closed. |
| **Sampling** (Int32) | Flattened samples each curve into a polyline for drawing lines. Points emits only the curves' own points, without separators, e.g. to mark or instance on them. AllPoints outputs every point of the geometry once, also points without primitives, e.g. a selection of points. |
| **PolygonEdges** (Int32) | Also outputs the edges of polygons as two-point lines, after the curves: All for every edge, Sharp only for open borders and edges whose faces meet at more than SharpAngle, e.g. the outline of extruded text without the lines across its caps. |
| **SharpAngle** (Single) | For PolygonEdges Sharp: faces meeting at a larger angle (degrees) get their shared edge drawn. |
| **SetF1To** (String) | — |
| **SetF2To** (String) | — |

## Outputs
| Name | Type |
|---|---|
| **OutBuffer** | T3.Core.DataTypes.BufferWithViews |

