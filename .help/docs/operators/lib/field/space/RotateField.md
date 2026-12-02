# RotateField

*in [Lib.field.space](README.md)*

Rotates the incoming field around the X, Y and Z axes.

It needs an incoming field like [BoxSDF] or [TorusSDF]. Render the result with [RaymarchField] and inspect it with [VisualizeFieldDistance].

See also: [RotateAxis], [TransformField]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputField** (ShaderGraphNode) | — |
| **Rotation** (Vector3) | Rotation in degrees around X, Y and Z. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

