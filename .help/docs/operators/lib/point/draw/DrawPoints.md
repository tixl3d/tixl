# DrawPoints

*in [Lib.point.draw](README.md)*

Draws a point buffer as camera-facing sprites.

The orientation of the points is ignored. The size is PointSize multiplied by the point's Scale (see UsePointsScale) and optionally its F1 or F2 attribute (see ScaleFactor). A PointSize of 1 results in a diameter of 0.2 world units; with SizeMode Pixels, PointSize is the diameter in pixels. Point colors are multiplied with Color and the optional texture, which replaces the default round shape.

Points are drawn in buffer order and not sorted by distance to the camera, which can cause artifacts with transparent blending. Try other blend modes or disable depth writing for additive effects. Very large points cause high fill rates and can drastically impact performance.

See also: [DrawBillboards], [DrawPointsShaded], [DrawLines], [DrawRibbons]
Also check out the [HowToDrawThings] and [HowToUsePoints] tutorials.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **GPoints** (BufferWithViews Required) | — |
| **PointSize** (Single) | Size of the points. A size of 1 results in a diameter of 0.2 world units. |
| **SizeMode** (Int32) | WorldUnits: PointSize 1 is 0.2 units across, so points shrink with distance. Pixels: PointSize is the diameter in pixels on the output, e.g. for markers that keep their size while zooming. |
| **ScaleFactor** (Int32) | Point attribute that multiplies the size: None, F1 or F2. |
| **UsePointsScale** (Boolean) | Multiplies the size with the point's Scale.x and Scale.y. |
| **Color** (Vector4) | Multiplied with the point colors and the texture. |
| **BlendMode** (Int32) | — |
| **AlphaCutOff** (Single) | Pixels with an alpha below this value are discarded. This avoids hard edges around transparent areas when depth writing is enabled. |
| **FadeNearest** (Single) | Points closer to the camera than this distance fade out; they are fully visible at twice the distance. 0 disables the fade. |
| **EnableZWrite** (Boolean) | Writes the points to the depth buffer so they can hide geometry drawn later. |
| **EnableZTest** (Boolean) | Hides points behind other geometry. |
| **Texture_** (Texture2D) | Replaces the default round shape. Multiplied with the point color. |
| **ColorField** (ShaderGraphNode) | Optional field that multiplies the color depending on the world position of each point. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

