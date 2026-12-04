# RepeatPolar

*in [Lib.field.space](README.md)*

Repeats the incoming field radially around an axis.

It needs an incoming field like [BoxSDF] or [TorusSDF]. Render the result with [RaymarchField] and inspect it with [VisualizeFieldDistance].

See also: [RepeatAxis], [ReflectField], [TwistField]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputField** (ShaderGraphNode) | — |
| **Axis** (Int32) | Axis around which the field is repeated. |
| **Repetitions** (Single) | Number of copies around the axis. |
| **Offset** (Single) | Rotates the copies around the axis. |
| **Mirror** (Boolean) | Mirrors every other copy. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

