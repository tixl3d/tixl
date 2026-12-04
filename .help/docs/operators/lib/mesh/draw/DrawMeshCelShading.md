# DrawMeshCelShading

*in [Lib.mesh.draw](README.md)*

Draws a mesh with gradient-based toon shading and dark silhouette edges.

The summed brightness of the point lights is mapped onto the Shading gradient, so the gradient defines the color bands. Set the gradient interpolation to Hold for hard cel bands, or use smooth interpolation for soft transitions. Surfaces facing away from the camera beyond EdgeThresold are drawn with EdgeColor.

AKA: toon, cel

Tips:
- Add at least one [PointLight] and balance its intensity with Brightness.

See also: [DrawMesh], [DrawMeshHatched]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Color** (Vector4) | Multiplied with the gradient color. |
| **EdgeColor** (Vector4) | — |
| **Brightness** (Single) | Multiplies the light brightness before it is looked up in the gradient. |
| **EdgeThresold** (Single) | Pixels whose normal faces the camera less than this value (0..1) are drawn with EdgeColor. Higher values give thicker edges. |
| **Shading** (Gradient) | Gradient that maps the light brightness (left: dark, right: bright) to colors. |
| **Culling** (CullMode) | Which faces are hidden.<br/><br/>None: both sides are drawn.<br/>Front: front faces are hidden, only back faces are visible.<br/>Back: back faces are hidden (default). |
| **EnableZTest** (Boolean) | If enabled, fragments hidden behind already drawn geometry (according to the depth buffer) are discarded. |
| **EnableZWrite** (Boolean) | If enabled, the mesh writes into the depth buffer so it can occlude itself and geometry drawn later. |
| **ColorMap** (Texture2D) | Optional albedo texture multiplied with the gradient color. |
| **Mesh** (MeshBuffers Required) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

