# MeshBoxProjectUV

*in [Lib.mesh.modify](README.md)*

Overwrites the UV coordinates of a mesh with a box projection.

Each vertex is projected onto the face of a projection box that its normal points to most, so walls, floors and ceilings all receive an undistorted texture. Faces are mapped as seen from outside the box, so the texture is never mirrored, and the +Z face matches [MeshProjectUV]. The box is transformed by the Translate, Rotate, Scale and Stretch settings.

Vertices shared between faces of different orientations get a single projection, which stretches the texture across those triangles. Use [SplitMeshVertices] before this operator to get clean seams.

AKA: uv, box mapping, cube mapping, triplanar, three planar projection, box project

See also: [MeshProjectUV], [TransformMeshUVs], [SplitMeshVertices]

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

