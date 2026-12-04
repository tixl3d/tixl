# VisualizeFieldDistance

*in [Lib.field.analyze](README.md)*

Draws a plane that visualizes the distance of a field with contour lines.

The plane can be moved and rotated through the field. This helps to understand a field, to inspect its Lipschitz continuity and to find causes of artifacts in [RaymarchField].

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **SdfField** (ShaderGraphNode Required) | — |
| **Center** (Vector3) | — |
| **Rotation** (Vector3) | — |
| **Size** (Vector2) | Width and height of the plane in world units. |
| **LineColor** (Vector4) | Color of the contour lines. |
| **Background** (Vector4) | Color of the areas between the contour lines. |
| **EnableZTest** (Boolean) | — |
| **EnableZWrite** (Boolean) | — |

## Outputs
| Name | Type |
|---|---|
| **DrawCommand** | T3.Core.DataTypes.Command |

