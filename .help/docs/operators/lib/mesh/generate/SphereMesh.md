# SphereMesh

*in [Lib.mesh.generate](README.md)*

Generates a UV sphere mesh.

It can be rendered with [DrawMesh], [DrawMeshUnlit], [DrawMeshHatched] and others, or used as a source for points with [MeshVerticesToPoints] or [PointsOnMesh]. To import meshes from other programs use [LoadObj].

AKA: ball, globe

See also: [IcosahedronMesh]

Also check out the [HowToDrawThings] tutorial.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Radius** (Single) | — |
| **Segments** (Int2) | X: number of divisions around the equator.<br/>Y: number of divisions from pole to pole. |

## Outputs
| Name | Type |
|---|---|
| **Data** | T3.Core.DataTypes.MeshBuffers |

