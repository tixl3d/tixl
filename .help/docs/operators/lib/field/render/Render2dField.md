# Render2dField

*in [Lib.field.render](README.md)*

Draws a 2D color field as a full-screen quad into the current render target.

The field is sampled at the normalized screen coordinates (0..1). Only ColorField is used; the remaining parameters currently have no effect.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **MaxSteps** (Single) | — |
| **StepSize** (Single) | — |
| **MinDistance** (Single) | — |
| **MaxDistance** (Single) | — |
| **Specular** (Vector4) | — |
| **Glow_** (Vector4) | — |
| **AmbientOcclusion** (Vector4) | — |
| **Background** (Vector4) | — |
| **Spec** (Vector2) | — |
| **AoDistance** (Single) | — |
| **Fog** (Single) | — |
| **LightPos** (Vector3) | — |
| **DistToColor** (Single) | — |
| **ColorField** (ShaderGraphNode) | The color field to draw. |

## Outputs
| Name | Type |
|---|---|
| **DrawCommand** | T3.Core.DataTypes.Command |

