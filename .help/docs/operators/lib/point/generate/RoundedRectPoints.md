# RoundedRectPoints

*in [Lib.point.generate](README.md)*

Generates a closed outline of a rectangle with rounded corners as a GPU point buffer, ready for [DrawLines].

The rectangle lies in the XY plane around Center. CornerRadius 0 gives sharp corners; in Relative mode 1 rounds the shorter side completely, in Absolute mode the value is the radius in units (always limited to half the shorter side), so a square becomes a circle and a rectangle a pill shape. CornerPoints sets how many points each rounded corner gets: 1 gives a plain rectangle, 2 a chamfered (cut) corner, 3 and more an increasingly smooth arc. Each corner can be switched between round and sharp individually. SubdivisionLength optionally splits long segments into evenly spaced points. With Close enabled, the first point is repeated at the end and a separator point is appended. F1 is 1, F2 runs from 0 to 1 along the outline.

AKA: rounded rectangle, rounded box, pill, chamfer, squircle, outline, frame

See also: [RadialPoints], [GridPoints], [DrawLines]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Center** (Vector3 Relevant) | Center of the rectangle. |
| **Pivot** (Vector2) | Offsets the rectangle from Center in units of its size, with Y pointing down. 0, 0.5 places the top edge at Center so it grows downwards. |
| **Size** (Vector2) | Width and height before UniformScale is applied. |
| **UniformScale** (Single) | Multiplies Size. |
| **CornerRadius** (Single) | 0 gives sharp corners. In Relative mode, 1 rounds the shorter side completely; in Absolute mode the value is the radius in units. Always limited to half the shorter side. |
| **CornerRadiusMode** (Int32) | Relative: CornerRadius 1 rounds the shorter side completely. Absolute: CornerRadius is the radius in units. Both are limited to half the shorter side. |
| **CornerPoints** (Int32) | Points per rounded corner: 1 plain rectangle, 2 chamfered corner, 3 or more an arc. |
| **RoundTopLeft** (Boolean) | — |
| **RoundTopRight** (Boolean) | — |
| **RoundBottomRight** (Boolean) | — |
| **RoundBottomLeft** (Boolean) | — |
| **SubdivisionLength** (Single) | If larger than 0, segments longer than this are split into evenly spaced points. Useful for displacing or animating the outline. |
| **Close** (Boolean) | Repeats the first point at the end and appends a separator. When off, the outline ends at the last corner before the start. |
| **StrokeWidth** (Single) | Written into the point Scale, which [DrawLines] uses as line width. |
| **Color** (Vector4) | — |

## Outputs
| Name | Type |
|---|---|
| **OutBuffer** | T3.Core.DataTypes.BufferWithViews |

