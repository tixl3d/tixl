# NGonCurves

*in [Lib.geometry.generate](README.md)*

Generates a regular polygon (triangle, square, hexagon, ...) as one closed curve in the XY plane.

The first corner points along +X before rotation, so 3 sides give a triangle pointing right. Stretch scales the shape after the rotation: 4 sides rotated by 45° and stretched become a rectangle. The curve consists of straight segments.

AKA: polygon, regular polygon, triangle, rectangle, hexagon, shape

Tips
- Build a flat arrow from a triangle (Sides 3) and a stretched square (Sides 4, Rotation 45): combine them with [CombineGeometry], merge the outlines with [MergeCurves] and fill them with [FillCurves], or extrude them with [ExtrudeCurves].

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Sides** (Int32) | Number of corners, at least 3. |
| **Radius** (Single) | Distance from the center to the corners. |
| **Rotation** (Single) | Counter-clockwise rotation around Z in degrees, applied before Stretch. |
| **Stretch** (Vector2) | Scales the rotated shape along X and Y. |
| **Center** (Vector3) | — |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Geometry |

