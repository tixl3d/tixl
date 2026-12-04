# DrawScene

*in [Lib.render.scene](README.md)*

Draws a scene setup with all its meshes, transforms and materials.

The scene setup usually comes from [LoadGltfScene]. Lights, environment and fog are taken from the context, e.g. from [PointLight], [SetEnvironment] and [SetFog].

AKA: gltf, glb, model, import

See also: [LoadGltfScene], [DrawMesh], [DefineMaterials]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Scene** (SceneSetup Required) | Scene setup, e.g. from [LoadGltfScene]. |
| **Color** (Vector4) | Color and alpha multiplied with all materials of the scene. |
| **UseSceneMaterials** (Boolean) | If enabled, the materials of the scene setup are used.<br/>If disabled, they are ignored and the context material (e.g. from [SetMaterial]) is used instead. |
| **UseMaterialId** (String) | If UseSceneMaterials is disabled, selects a named material defined with [DefineMaterials]. |
| **BlendMode** (Int32) | — |
| **FillMode** (Int32) | Draws the surfaces filled or as wireframe. |
| **Culling** (CullMode) | None = Both sides of the surfaces are visible<br/>Front = Front faces are hidden, back faces are visible<br/>Back = Back faces are hidden (default) |
| **Shading** (Int32) | Default = Smooth shading with the mesh normals<br/>Flat = Faceted shading computed per triangle |
| **SpecularAA** (Single) | Reduces specular aliasing on silhouettes and in high-frequency normal map regions. |
| **EnableZTest** (Boolean) | If enabled, surfaces hidden behind other content in the depth buffer are discarded. |
| **EnableZWrite** (Boolean) | If enabled, the scene writes to the depth buffer and can hide content drawn later. |
| **AlphaCutOff** (Single) | Pixels with an alpha below this threshold are discarded. Useful for foliage or cut-out textures. |
| **Filter** (Filter) | Texture filtering method. |
| **WrapMode** (TextureAddressMode) | Defines how textures are repeated outside of their 0 to 1 coordinate range. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

