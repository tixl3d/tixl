# DrawLinesShaded

*in [Lib.point.draw](README.md)*

Draws lines from a point buffer as PBR-shaded tubes using the material defined by [SetMaterial].

Each segment is a camera-facing quad that ray-traces a round-capped tube, so tubes stay perfectly round at any distance and joints stay round at any bend angle, for two triangles per segment. Separators (NaN points) split the buffer into separate lines.

Between points the tube runs straight. Smoothing averages each point with its neighbours to remove jaggy corners; line ends stay in place.

AKA: tubes, shaded lines, pipes

Tips
- For textures around the tube, few-sided or elliptic profiles, flat ends, mitered corners or faceted shading, use [DrawTubes]. It builds real geometry, so it costs more per segment.

See also: [DrawLines], [DrawRibbons], [DrawTubes], [DrawPointsShaded]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **GPoints** (BufferWithViews Required) | — |
| **Color** (Vector4) | — |
| **Width** (Single) | Diameter of the tubes in world units. |
| **WidthFactor** (Int32) | Point attribute that multiplies the width: None, F1 or F2. |
| **UsePointScale** (Boolean) | Multiplies the width with the point's Scale.x. |
| **Smoothing** (Int32) | How many neighbours on each side are averaged into each point. Removes jaggy corners; 0 draws the points as they are. |
| **MaxSegmentLength** (Single) | Breaks lines where two points are further apart than this, like a separator, for example where a trail wraps around. 0 keeps all segments. |
| **FlatCaps** (Boolean) | Cuts the lines at their joints and ends instead of rounding them. Transparent lines then no longer blend their joints twice; line ends are closed with flat discs. |
| **EnableZWrite** (Boolean) | Writes the tubes to the depth buffer so they can hide geometry drawn later. |
| **EnableZTest** (Boolean) | Hides lines behind other geometry. |
| **BlendMode** (Int32) | — |
| **FadeNearest** (Single) | Lines closer to the camera than this distance fade out; they are fully visible at twice the distance. 0 disables the fade. |
| **ColorField** (ShaderGraphNode) | Optional field that multiplies the color depending on the world position of the tube surface. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

