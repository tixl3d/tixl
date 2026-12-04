# LoadObj

*in [Lib.mesh.generate](README.md)*

Loads a mesh from a Wavefront .obj file.

The result can be rendered with [DrawMesh], [DrawMeshUnlit], [DrawMeshHatched] and others, or used as a source for points with [MeshVerticesToPoints] or [PointsOnMesh]. All surfaces must have valid UVs, otherwise they appear black. For importing meshes together with their materials use [LoadGltfScene] with [DrawScene].

AKA: import, model, wavefront

See also: [CubeMesh], [CylinderMesh], [QuadMesh], [SphereMesh], [TorusMesh]

Also check out the [HowToDrawThings] tutorial.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Path** (String) | Path to the Wavefront .obj file. |
| **UseGPUCaching** (Boolean) | Shares the loaded mesh between all LoadObj operators using the same file. A cached mesh ignores later changes of ScaleFactor and SortVertices. |
| **ClearGPUCache** (Boolean) | While enabled, the shared mesh cache is cleared on every update. |
| **SortVertices** (Int32) | Sorts the vertex order along an axis, which affects the order of points created with [MeshVerticesToPoints]. Ignore keeps the file order. |
| **ScaleFactor** (Single) | — |

## Outputs
| Name | Type |
|---|---|
| **Data** | T3.Core.DataTypes.MeshBuffers |

