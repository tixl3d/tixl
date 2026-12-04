# DrawPointsDOF

*in [Lib.point.draw](README.md)*

Draws a point buffer as camera-facing sprites sorted by their distance to the camera.

Before drawing, the points are sorted into SortBucketCount distance buckets of BucketSize, which reduces artifacts with transparent blending.

See also: [DrawPoints]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **GPoints** (BufferWithViews Required) | — |
| **PointSize** (Single) | — |
| **ScaleFactor** (Int32) | Point attribute that multiplies the size: None, F1 or F2. |
| **UsePointsScale** (Boolean) | Multiplies the size with the point's Scale.x and Scale.y. |
| **Color** (Vector4) | — |
| **BlendMode** (Int32) | — |
| **AlphaCutOff** (Single) | Pixels with an alpha below this value are discarded. |
| **FadeNearest** (Single) | Points closer to the camera than this distance fade out; they are fully visible at twice the distance. 0 disables the fade. |
| **EnableZWrite** (Boolean) | Writes the points to the depth buffer so they can hide geometry drawn later. |
| **EnableZTest** (Boolean) | Hides points behind other geometry. |
| **Texture_** (Texture2D) | — |
| **DofShape** (Vector2) | — |
| **InputField** (ShaderGraphNode) | Optional field that multiplies the color depending on the world position of each point. |
| **SortBucketCount** (Int32) | Number of distance buckets used for sorting (2 to 256). |
| **BucketSize** (Single) | Distance range covered by one sorting bucket, in world units. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

