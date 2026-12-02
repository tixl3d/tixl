# NGonMesh

*in [Lib.mesh.generate](README.md)*

Generates a flat regular polygon or disc mesh with a shared center vertex.

It can be rendered with [DrawMesh], [DrawMeshUnlit], [DrawMeshHatched] and others, or used as a source for points with [MeshVerticesToPoints] or [PointsOnMesh]. To import meshes from other programs use [LoadObj].

AKA: circle, disc, polygon

See also: [CylinderMesh], [QuadMesh]

Also check out the [HowToDrawThings] tutorial.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Segments** (Int32) | Number of corners. |
| **Radius** (Single) | — |
| **Stretch** (Vector2) | Scales the shape along X (width) and Y (height). |
| **Center** (Vector3) | Moves the mesh. |
| **Rotation** (Vector3) | Rotation in degrees. |
| **TextureMode** (Int32) | How UVs are mapped.<br/><br/>Planar: projects the texture onto the disc.<br/>Circular: U follows the angle, V goes from the center (0) to the edge (1).<br/>CircularScaled: like Circular, but V at the edge equals the radius. |

## Outputs
| Name | Type |
|---|---|
| **Data** | T3.Core.DataTypes.MeshBuffers |

