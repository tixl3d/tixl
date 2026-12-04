# LoadGltfScene

*in [Lib.render.scene](README.md)*

Loads a scene with meshes, materials, transforms, skeletons and animations from a glTF file.

Supports .glb files as well as .gltf files with their .bin and texture files. Connect the ResultSetup output to [DrawScene] to render it. The Mesh and Material outputs provide a single child selected by MeshChildIndex, e.g. for [DrawMesh]. MeshChildIndex -1 merges all children into one mesh (useful for characters split into one part per material). Rigged and animated models can be used with [SampleGltfAnimation], [PoseToSkinMatrices] and [SkinMesh].

AKA: gltf, glb, model, import, scene

See also: [DrawScene], [LoadObj]

Also check out the [HowToDrawThings] tutorial.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Path** (String) | Path to a .glb or .gltf file. |
| **Setup** (SceneSetup) | Stores the scene setup loaded from the file. Usually not connected. |
| **CombineBuffer** (Boolean) | Merges all meshes of the scene into one combined buffer with chunks. |
| **TriggerUpdate** (Boolean) | Reloads the file. |
| **OffsetRoughness** (Single) | This is a temporary offset that probably will become obsolete soon. |
| **OffsetMetallic** (Single) | This is a temporary offset that probably will become obsolete soon. |
| **MeshChildIndex** (Int32) | Defines which visible child will be used for Mesh and Material output. -1 merges all children into one mesh with the first child's material. For skinned scenes, only the parts bound to the first skeleton are merged. |

## Outputs
| Name | Type |
|---|---|
| **ResultSetup** | T3.Core.DataTypes.SceneSetup |
| **Mesh** | T3.Core.DataTypes.MeshBuffers |
| **Material** | T3.Core.Rendering.Material.PbrMaterial |
| **SkinWeights** | T3.Core.DataTypes.BufferWithViews |
| **SkeletonPoints** | T3.Core.DataTypes.BufferWithViews |

