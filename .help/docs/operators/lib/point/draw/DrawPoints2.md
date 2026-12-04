# DrawPoints2

*in [Lib.point.draw](README.md)*

Draws a point buffer as camera-facing sprites using a Radius parameter.

Note: This variant was not updated to the current point shader. Its parameters no longer match the shader layout, so points are discarded and FadeNearest and UseWForSize have no effect. Use [DrawPoints] instead.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **GPoints** (BufferWithViews Required) | — |
| **Color** (Vector4) | — |
| **Radius** (Single) | — |
| **Texture_** (Texture2D) | — |
| **EnableZWrite** (Boolean) | — |
| **EnableZTest** (Boolean) | — |
| **BlendMode** (Int32) | — |
| **FadeNearest** (Single) | — |
| **UseWForSize** (Boolean) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

