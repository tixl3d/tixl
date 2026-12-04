# QuadMesh

*in [Lib.mesh.generate](README.md)*

Generates a flat subdivided rectangle mesh.

It can be rendered with [DrawMesh], [DrawMeshUnlit], [DrawMeshHatched] and others, or used as a source for points with [MeshVerticesToPoints] or [PointsOnMesh]. To import meshes from other programs use [LoadObj].

AKA: plane, quad, rectangle, grid

See also: [NGonMesh], [CubeMesh]

Also check out the [HowToDrawThings] tutorial.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Segments** (Int2) | Number of subdivisions along X and Y. |
| **Stretch** (Vector2) | Size along X (width) and Y (height). |
| **Scale** (Single) | — |
| **Pivot** (Vector2) | Offsets the position of the pivot point (center).<br/><br/>This is helpful to change the point around which the Mesh rotates / along which it is scaled. |
| **Center** (Vector3) | Moves the mesh. |
| **Rotation** (Vector3) | Rotates the Mesh |

## Outputs
| Name | Type |
|---|---|
| **Data** | T3.Core.DataTypes.MeshBuffers |

