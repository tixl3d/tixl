# TransformMesh

*in [Lib.mesh.modify](README.md)*

Translates, rotates and scales the vertices of a mesh.

Unlike [Transform], which only changes how a mesh is drawn, this creates new vertex data, so subsequent mesh operators work with the transformed positions. Normals and tangents are transformed as well.

AKA: move, rotate, scale

See also: [TransformMeshUVs], [DeformMesh]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Mesh** (MeshBuffers Required) | — |
| **Translation** (Vector3) | Moves the mesh. |
| **Rotation** (Vector3) | Rotation in degrees around the X, Y and Z axes. |
| **Scale** (Vector3) | Scales the mesh along X, Y and Z. |
| **UniformScale** (Single) | Scales the mesh uniformly. |
| **UseVertexSelection** (Boolean) | Weights the transformation by the vertex selection, e.g. from [SelectVertices]. |
| **Pivot** (Vector3) | Center of rotation and scaling. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.MeshBuffers |

