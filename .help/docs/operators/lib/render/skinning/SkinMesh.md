# SkinMesh

*in [Lib.render.skinning](README.md)*

Deforms a mesh with skin weights and skinning matrices on the GPU.

Connect the Mesh output of a [LoadGltfScene] with a rigged model, which carries its skin weights, and the matrices from [PoseToSkinMatrices]. A connected SkinWeights input, e.g. from [BindToSkeleton], replaces the mesh's own weights. The result is a regular mesh in the standard vertex layout, so it can be rendered and processed like any other mesh.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Mesh** (MeshBuffers Required) | Mesh in its bind pose. |
| **SkinWeights** (BufferWithViews Relevant) | Skin weights matching the mesh vertices, e.g. from [BindToSkeleton]. Without a connection, the weights the mesh carries are used (meshes of a rigged [LoadGltfScene] have them). |
| **SkinMatrices** (BufferWithViews Required) | Skinning matrices from [PoseToSkinMatrices]. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.MeshBuffers |

