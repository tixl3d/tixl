# DrawClosedLines

*in [Lib.point.draw](README.md)*

Draws a point buffer as camera-facing lines and connects the last point of each shape back to its first.

Works like [DrawLines], but closes the shapes. By default the whole buffer forms one closed shape; PointsPerShape splits it into multiple shapes with a fixed number of points.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **GPoints** (BufferWithViews Required) | — |
| **Color** (Vector4) | — |
| **LineWidth** (Single) | Width of the lines. Multiplied by each point's Scale.x and the attribute selected in WidthFactor. |
| **LineOffset** (Single) | — |
| **WidthFactor** (Int32) | Point attribute that multiplies the line width: None, F1 or F2. |
| **PointsPerShape** (Int32) | Number of points per closed shape. 0 uses the whole buffer as one shape. Useful when drawing shapes copied with [RepeatAtPoints]. |
| **ShrinkWithDistance** (Single) | 0 keeps a constant width on screen, 1 makes lines thinner with distance like regular geometry. |
| **EnableZTest** (Boolean) | Hides lines behind other geometry. |
| **Texture_** (Texture2D) | — |
| **BlendMod** (Int32) | — |
| **EnableZWrite** (Boolean) | Writes the lines to the depth buffer so they can hide geometry drawn later. |
| **TransitionProgress** (Single) | Offsets the U texture coordinate, e.g. to scroll a texture along the lines. |
| **WrapMode** (TextureAddressMode) | — |
| **UvScale** (Single) | Scales the U texture coordinate along the lines. |
| **UvScaleFX** (Int32) | — |
| **FadeOutTooLong** (Single) | Segments longer than this length fade out and are hidden at twice the length. Negative values disable the fade. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

