# DrawLines

*in [Lib.point.draw](README.md)*

Draws a point buffer as camera-facing lines connecting consecutive points.

The line width is LineWidth multiplied by each point's Scale.x and optionally its F1 or F2 attribute (see WidthFactor). Separator points (with NaN scale) split the buffer into multiple disconnected lines. The orientation of the points is ignored; use [DrawRibbons] or [DrawTubes] for oriented or 3D lines.

Long segments that intersect the camera plane (one point in front of and one behind the camera) are not rendered correctly; use [DrawRayLines] for these.

Drawing lines is fast: depending on the graphics card, millions of segments per frame are possible. Performance depends more on the screen area covered by the lines (render resolution and MSAA) than on the point count.

See also: [DrawClosedLines], [DrawLinesBuildup], [DrawPoints]
Also check out the [HowToUsePoints] tutorial.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **GPoints** (BufferWithViews Required) | — |
| **Color** (Vector4) | Defines the color of the Lines.<br/>If a Texture is used this color will be multiplied. |
| **LineWidth** (Single) | Width of the lines. Multiplied by each point's Scale.x and the attribute selected in WidthFactor. |
| **WidthFactor** (Int32) | Point attribute that multiplies the line width: None, F1 or F2. |
| **ShrinkWithDistance** (Single) | 0 keeps a constant width on screen, 1 makes lines thinner with distance like regular geometry. |
| **EnableZTest** (Boolean) | Hides lines behind other geometry. |
| **Texture_** (Texture2D) | Texture applied along the lines. U runs along the line, V across it. |
| **BlendMod** (Int32) | — |
| **EnableZWrite** (Boolean) | Writes the lines to the depth buffer so they can hide geometry drawn later. |
| **TransitionProgress** (Single) | Offsets the U texture coordinate, e.g. to scroll a texture along the lines. |
| **WrapMode** (TextureAddressMode) | How the texture repeats outside 0..1:<br/><br/>Wrap: Repeats continuously.<br/>Mirror: Repeats mirrored.<br/>Clamp: Stretches the edge pixels.<br/>Border: Uses the border color.<br/>MirrorOnce: Mirrors once, then clamps. |
| **UvScale** (Single) | Scales the U texture coordinate along the lines. |
| **UvScaleFX** (Int32) | Source of the U texture coordinate: Stretch maps 0..1 across the whole buffer, UFromFX1 and UFromFX2 use the point's F1 or F2 attribute. |
| **FadeOutTooLong** (Single) | Segments longer than this length fade out and are hidden at twice the length. Negative values disable the fade. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

