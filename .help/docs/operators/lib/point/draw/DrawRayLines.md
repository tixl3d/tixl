# DrawRayLines

*in [Lib.point.draw](README.md)*

Draws line segments as camera-facing geometry that can intersect the camera near plane.

Unlike [DrawLines], the segments are built in camera space without screen-space miter joints, so long segments that pass behind the camera are rendered correctly. The width is constant in world units.

See also: [DrawLines]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **GPoints** (BufferWithViews Required) | — |
| **Color** (Vector4) | — |
| **Size** (Single) | Width of the lines: Size / 1000 world units. |
| **ShrinkWithDistance** (Single) | — |
| **TransitionProgress** (Single) | — |
| **UseWForWidth** (Single) | — |
| **UseWAsTexCoordV** (Boolean) | — |
| **Texture_** (Texture2D) | — |
| **EnableTest** (Boolean) | — |
| **EnableDepthWrite** (Boolean) | — |
| **BlendMod** (Int32) | — |
| **WidthFactor** (Int32) | Point attribute that multiplies the width: 0 = none, 1 = F1, 2 = F2. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

