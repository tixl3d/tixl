# DrawRibbons

*in [Lib.point.draw](README.md)*

Draws a point buffer as flat ribbons oriented by the point rotations.

The ribbons extend along each point's local X axis (rotated by Spin and Twist), so unlike [DrawLines] they don't face the camera. Separator points split the buffer into multiple ribbons.

See also: [DrawLines], [DrawTubes], [DrawPoints], [DrawBillboards]
Also check out the [HowToUsePoints] tutorial.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **GPoints** (BufferWithViews Required) | — |
| **Color** (Vector4) | — |
| **Width** (Single) | Half the width of the ribbons in world units. |
| **Spin** (Single) | Rotates the ribbons around their direction, in degrees. |
| **Twist** (Single) | Additional rotation in degrees that increases from 0 at the first point to Twist at the last point of the buffer. |
| **TextureMode** (Int32) | How the U texture coordinate is mapped along the buffer:<br/><br/>RelativeStartEnd: From TextureRange.x to TextureRange.y.<br/>StartRepeat: Starts at TextureRange.x and repeats TextureRange.y times.<br/>Tile: Repeats the texture on every segment, offset by TextureRange.<br/>UseW: Uses the point's F1 attribute. |
| **TextureRange** (Vector2) | Range or offset of the texture coordinates, depending on TextureMode. |
| **EnableDepthWrite** (Boolean) | Defines whether Ribbons cover themselves or are covered by or cover other 3D elements. |
| **BlendMod** (Int32) | — |
| **Culling** (CullMode) | None draws both sides. Front hides the front faces, Back hides the back faces. |
| **UseWAsWeight** (Boolean) | Multiplies the width with the point's F1 attribute. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

