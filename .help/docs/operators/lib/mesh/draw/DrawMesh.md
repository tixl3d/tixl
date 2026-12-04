# DrawMesh

*in [Lib.mesh.draw](README.md)*

Draws a mesh with PBR shading using the current material, lights, fog and environment.

If no [SetEnvironment] or lights are defined, the render target provides a default reflection and two point lights attached to the camera. These can be overridden with [SetEnvironment], [SetMaterial], [SetPointLight] and [SetFog] further up the graph. Inside a [SetShadow] the mesh casts and receives its shadow. Fill mode and culling allow wireframe or double-sided rendering.

See also: [DrawMeshUnlit], [DrawMeshHatched], [DrawMeshAtPoints], [SetShadow]

Also check out the [HowToDrawThings] tutorial.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Mesh** (MeshBuffers Required) | — |
| **Color** (Vector4) | Tints the mesh. Multiplied with the material colors set by [SetMaterial]. |
| **AlphaCutOff** (Single) | Fragments with an alpha below this value are discarded. 0 disables alpha testing. |
| **BlendMode** (Int32) | — |
| **FillMode** (Int32) | Solid or wireframe rendering. |
| **Culling** (CullMode) | Which faces are hidden.<br/><br/>None: both sides are drawn.<br/>Front: front faces are hidden, only back faces are visible.<br/>Back: back faces are hidden (default). |
| **Shading** (Int32) | Default: uses the mesh normals.<br/>Flat: computes facet normals per pixel, giving a faceted look. |
| **SpecularAA** (Single) | Reduces specular aliasing on silhouettes and in high-frequency normal map regions. |
| **EnableZTest** (Boolean) | If enabled, fragments hidden behind already drawn geometry (according to the depth buffer) are discarded. |
| **EnableZWrite** (Boolean) | If enabled, the mesh writes into the depth buffer so it can occlude itself and geometry drawn later. |
| **Filter** (Filter) | Texture filtering mode. |
| **WrapMode** (TextureAddressMode) | How the texture is sampled outside the 0..1 UV range.<br/><br/>Wrap: repeats.<br/>Mirror: repeats mirrored.<br/>Clamp: extends the edge pixels.<br/>Border: uses the sampler border color.<br/>MirrorOnce: mirrors once, then clamps. |
| **UseMaterialId** (String) | Selects a material by name from the materials available in the current context, instead of the active default material. |
| **FragmentField** (ShaderGraphNode) | Optional field whose color is multiplied with each fragment, evaluated at the world position.<br/><br/>Try [SphereSDF] -> [SDFToColor] -> FragmentField. |
| **ShaderDefines** (String) | Additional HLSL code inserted into the generated shader, e.g. #define statements or helper functions. Invalid code breaks rendering. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

