# MeshVerticesToPoints

*in [Lib.point.generate](README.md)*

Creates a point at each vertex of the connected mesh.

Intended as a helper to analyze meshes, e.g. with [DrawPoints] combined with [DrawMesh] with FillMode set to Wireframe (similar to [VisualizeMesh]).

See also: [MeshFacesPoints], [PointsOnMesh], [LoadObj]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Mesh** (MeshBuffers Required) | — |
| **W** (Single) | Defines W / the size of the points. |
| **OffsetByTBN** (Vector3) | Moves the points along one of the axes of the normal |

## Outputs
| Name | Type |
|---|---|
| **OutBuffer** | T3.Core.DataTypes.BufferWithViews |

