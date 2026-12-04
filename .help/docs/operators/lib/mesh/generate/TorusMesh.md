# TorusMesh

*in [Lib.mesh.generate](README.md)*

Generates a torus mesh.

It can be rendered with [DrawMesh], [DrawMeshUnlit], [DrawMeshHatched] and others, or used as a source for points with [MeshVerticesToPoints] or [PointsOnMesh]. To import meshes from other programs use [LoadObj].

AKA: donut, ring

See also: [CylinderMesh]

Also check out the [HowToDrawThings] tutorial.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Axis** (Int32) | — |
| **Radius** (Single) | Radius of the ring. |
| **Thickness** (Single) | Radius of the tube. |
| **Segments** (Int2) | X: subdivisions around the ring.<br/>Y: subdivisions around the tube. |
| **Spin** (Vector2) | Rotates the geometry in degrees.<br/>X: around the ring.<br/>Y: around the tube. |
| **Fill** (Vector2) | Angle of the generated part in degrees, 360 closes the shape.<br/>X: around the ring.<br/>Y: around the tube. |
| **SmoothAngle** (Single) | If the angle between adjacent segments exceeds this value (in degrees), the torus is shaded flat instead of smooth. |

## Outputs
| Name | Type |
|---|---|
| **Data** | T3.Core.DataTypes.MeshBuffers |

