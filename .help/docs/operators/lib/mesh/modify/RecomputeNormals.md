# RecomputeNormals

*in [Lib.mesh.modify](README.md)*

Recomputes smooth vertex normals and tangents from the faces of a mesh.

Useful after deformations like [DeformMesh] or [DisplaceMesh] that move vertices without updating their normals. Normals are averaged over all faces sharing a vertex, so split vertices (e.g. from [SplitMeshVertices]) result in flat shading.

See also: [FlipNormals], [SplitMeshVertices]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputMesh** (MeshBuffers Required) | — |
| **RecomputeIndices** (Boolean) | Currently has no effect. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.MeshBuffers |

