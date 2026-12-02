# DisplaceMesh

*in [Lib.mesh.modify](README.md)*

Displaces the vertices of a mesh by the colors of a texture sampled at their UV coordinates.

The texture alpha is always applied as a factor. Normals are not updated; use [RecomputeNormals] afterwards for correct shading.

AKA: heightmap, displacement

See also: [TextureDisplaceMesh], [DisplaceMeshNoise], [ScatterMeshFaces]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputMesh** (MeshBuffers Required) | — |
| **Mode** (Int32) | Surface: moves the vertices along their normal by the average brightness.<br/>Surface_XYZ: uses RGB as an offset in the tangent space of each vertex (R: tangent, G: bitangent, B: normal).<br/>World_XYZ: uses RGB as an offset along the X, Y and Z axes of the mesh. |
| **Amount** (Single) | Strength of the displacement. |
| **AmountDistribution** (Vector3) | Weights per axis for the color channels. In Surface mode only Z (the normal direction) is used. |
| **Offset** (Vector3) | Constant offset added to the texture value before it is scaled by Amount. In the Surface modes it is in tangent space. |
| **Texture** (Texture2D Required) | Displacement texture. |
| **UvSelection** (Int32) | UV set used to sample the texture. |
| **WrapMode** (Int32) | How the texture repeats outside the 0..1 UV range. |
| **ScaleUV** (Vector2) | Scales the UV coordinates used to sample the texture. |
| **UseVertexSelection** (Boolean) | Weights the displacement by the vertex selection, e.g. from [SelectVertices]. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.MeshBuffers |

