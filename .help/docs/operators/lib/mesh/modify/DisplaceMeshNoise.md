# DisplaceMeshNoise

*in [Lib.mesh.modify](README.md)*

Displaces the vertices of a mesh with 3D simplex noise.

Tangents and normals are updated by sampling the noise at neighboring positions, so shading follows the displacement.

AKA: noise, turbulence, wobble

See also: [DisplaceMesh], [TextureDisplaceMesh]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputMesh** (MeshBuffers Required) | — |
| **Amount** (Single) | Strength of the displacement. 100 corresponds to a maximum offset of about one unit. |
| **Frequency** (Single) | Scale of the noise pattern. Higher values create smaller details. |
| **Variation** (Single) | Random noise offset per vertex. |
| **Phase** (Single) | Moves through the noise; can be animated. |
| **AmountDistribution** (Vector3) | Scales the displacement per axis. |
| **RotationLookupDistance** (Single) | Distance of the neighboring samples used to compute the new tangents and normals, relative to the noise frequency. |
| **UseWAsWeight** (Single) | Currently has no effect. |
| **Space** (Int32) | Position used to sample the noise.<br/><br/>PointSpace: the UV coordinates of the vertex.<br/>WorldSpace: the vertex position transformed to world space.<br/>ObjectSpace: the vertex position of the mesh. |
| **Direction** (Int32) | WorldSpace: the noise offsets along the X, Y and Z axes.<br/>SurfaceNormal: the noise offsets in the tangent space of each vertex, so Z moves along the normal. |
| **OffsetDirection** (Single) | Constant value added to the noise before scaling, which shifts the displacement in one direction. |
| **UseVertexSelection** (Boolean) | Weights the displacement by the vertex selection, e.g. from [SelectVertices]. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.MeshBuffers |

