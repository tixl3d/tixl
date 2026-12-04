# TransformMeshUVs

*in [Lib.mesh.modify](README.md)*

Translates, rotates and scales the existing UV coordinates of a mesh.

The result becomes visible when the mesh is drawn with a texture, e.g. with [DrawMesh]. To replace the UVs with a planar projection use [MeshProjectUV].

AKA: uv, texture coordinates

See also: [MeshProjectUV], [ReprojectToUV], [VisualizeUvMap]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputMesh** (MeshBuffers Required) | — |
| **Translate** (Vector3) | Moves the UV coordinates linearly |
| **Rotate** (Vector3) | Rotates the UV coordinates around the pivot. Only the Z component is meaningful for UVs. |
| **Stretch** (Vector3) | Scales the UV coordinates linearly per axis |
| **Uniformscale** (Single) | Scales the UV coordinates linearly |
| **UseVertexSelection** (Boolean) | Defines whether only selected vertices should be affected by the manipulation |
| **Pivot** (Vector3) | Moves the center point of the UV manipulations for rotations or scaling |
| **TexCoord2** (Boolean) | Transforms TexCoord2 instead of TexCoord. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.MeshBuffers |

