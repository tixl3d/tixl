# DrawPointsShaded

*in [Lib.point.draw](README.md)*

Draws a point buffer as PBR-shaded spheres using the material defined by [SetMaterial].

The size is PointSize multiplied by the point's Scale (see UsePointScale) and optionally its F1 or F2 attribute (see ScaleFactor).

Note: This operator was previously called "DrawMeshAsSpheres".

See also: [DrawPoints], [DrawMeshAtPoints]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **GPoints** (BufferWithViews Required) | — |
| **PointSize** (Single) | — |
| **ScaleFactor** (Int32) | Point attribute that multiplies the size: None, F1 or F2. |
| **UsePointScale** (Boolean) | Multiplies the size with the point's Scale.x and Scale.y. |
| **Color** (Vector4) | — |
| **EnableZWrite** (Boolean) | Writes the points to the depth buffer so they can hide geometry drawn later. |
| **EnableZTest** (Boolean) | Hides points behind other geometry. |
| **BlendMode** (Int32) | — |
| **FadeNearest** (Single) | Points closer to the camera than this distance fade out; they are fully visible at twice the distance. 0 disables the fade. |
| **ColorField** (ShaderGraphNode) | Optional field that multiplies the color depending on the world position of each point. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

