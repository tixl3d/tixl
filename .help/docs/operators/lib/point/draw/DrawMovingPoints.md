# DrawMovingPoints

*in [Lib.point.draw](README.md)*

Draws a point buffer as camera-facing sprites that stretch along their movement on screen.

A copy of the previous frame's buffer is kept internally to compute the motion of each point, so the buffer must keep its point order between frames, e.g. with [PointSimulation] or a [ParticleSystem].

See also: [DrawPoints]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **GPoints** (BufferWithViews Required) | — |
| **PointSize** (Single) | — |
| **VelocityStretch** (Single) | Stretch factor along the movement direction for fast-moving points. |
| **VelocityJumpThreshold** (Single) | Points that moved further than this distance since the last frame (e.g. after a reset) are not stretched. |
| **ScaleFactor** (Int32) | Point attribute that multiplies the size: None, F1 or F2. |
| **UsePointsScale** (Boolean) | Multiplies the size with the point's Scale.x and Scale.y. |
| **Color** (Vector4) | — |
| **BlendMode** (Int32) | — |
| **AlphaCutOff** (Single) | Pixels with an alpha below this value are discarded. |
| **FadeNearest** (Single) | Points closer to the camera than this distance fade out; they are fully visible at twice the distance. 0 disables the fade. |
| **EnableZWrite** (Boolean) | Writes the points to the depth buffer so they can hide geometry drawn later. |
| **EnableZTest** (Boolean) | Hides points behind other geometry. |
| **Texture_** (Texture2D) | — |
| **ColorField** (ShaderGraphNode) | Optional field that multiplies the color depending on the world position of each point. |
| **TextureAtlasRows** (Int32) | Number of rows in the texture. The row is selected by the amount of stretching. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

