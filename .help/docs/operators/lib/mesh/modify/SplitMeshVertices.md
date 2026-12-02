# SplitMeshVertices

*in [Lib.mesh.modify](README.md)*

Gives every face of a mesh its own three vertices, so faces no longer share vertices.

This allows faces to be moved independently, e.g. with [ScatterMeshFaces], and enables flat shading.

AKA: unweld, explode, facet

See also: [RecomputeNormals], [ScatterMeshFaces]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputMesh** (MeshBuffers Required) | — |
| **ShadeFlat** (Single) | Blends the vertex normals towards the face normal. 1 gives a faceted look. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.MeshBuffers |

