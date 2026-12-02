# DrawMeshWithShadow

*in [Lib.mesh.draw](README.md)*

Obsolete. Use [DrawMesh] inside [SetShadow] instead, which sets the shadow color, bias and offset for all draws inside it.

Draws a mesh with PBR shading and shadows from a shadow map.

Requires [SetShadow] further up the graph and a light such as [SetPointLight] or [PointLight]. The first light also defines a soft spotlight cone outside of which everything is treated as shadowed.

See also: [DrawMesh], [SetShadow]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Mesh** (MeshBuffers Required) | — |
| **Color** (Vector4) | Tints the mesh. Multiplied with the material colors set by [SetMaterial]. |
| **AlphaCutOff** (Single) | Fragments with an alpha below this value are discarded. 0 disables alpha testing. |
| **BlendMode** (Int32) | — |
| **FillMode** (Int32) | Solid or wireframe rendering. |
| **Culling** (CullMode) | Which faces are hidden.<br/><br/>None: both sides are drawn.<br/>Front: front faces are hidden, only back faces are visible.<br/>Back: back faces are hidden (default). |
| **EnableZTest** (Boolean) | If enabled, fragments hidden behind already drawn geometry (according to the depth buffer) are discarded. |
| **EnableZWrite** (Boolean) | If enabled, the mesh writes into the depth buffer so it can occlude itself and geometry drawn later. |
| **ShadowColor** (Vector4) | Color of shadowed areas. Alpha controls the shadow intensity. |
| **ShadowBias** (Single) | Depth tolerance when comparing against the shadow map. Increase it to remove shadow acne, decrease it if shadows detach from objects. |
| **ShadowOffset** (Single) | Offsets the shadow lookup position along the surface normal. Helps against self-shadowing artifacts. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

