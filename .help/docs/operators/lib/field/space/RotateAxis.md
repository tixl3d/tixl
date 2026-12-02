# RotateAxis

*in [Lib.field.space](README.md)*

Rotates the incoming field around a single axis.

It needs an incoming field like [BoxSDF] or [TorusSDF]. Render the result with [RaymarchField] and inspect it with [VisualizeFieldDistance].

See also: [RotateField], [TransformField]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputField** (ShaderGraphNode) | — |
| **Rotation** (Single) | Rotation angle in degrees. |
| **Axis** (Int32) | — |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

