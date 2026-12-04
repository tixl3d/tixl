# MeshProjectUV

*in [Lib.mesh.modify](README.md)*

Overwrites the UV coordinates of a mesh with a planar projection.

The vertex positions are transformed by the Translate, Rotate, Scale and Stretch settings and projected along the Z axis. The result becomes visible when the mesh is drawn with a texture, e.g. with [DrawMesh].

AKA: uv, projection, planar mapping

See also: [TransformMeshUVs], [ReprojectToUV]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Mesh** (MeshBuffers) | — |
| **Translate** (Vector3) | Moves the position of the planar mapping |
| **Rotate** (Vector3) | Rotates the projection plane in degrees. |
| **Stretch** (Vector3) | Scales the mapping of the individual axes |
| **Scale** (Single) | Uniformly scales the mapping |
| **ToTexCoord2** (Boolean) | Writes the projection to TexCoord2 instead of TexCoord. |

## Outputs
| Name | Type |
|---|---|
| **OutBuffer** | T3.Core.DataTypes.MeshBuffers |

