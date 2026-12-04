# RepeatField3

*in [Lib.field.space](README.md)*

Repeats the incoming field infinitely along all three axes.

It needs an incoming field like [BoxSDF] or [TorusSDF]. Render the result with [RaymarchField] and inspect it with [VisualizeFieldDistance].

See also: [RepeatAxis], [RepeatFieldLimit], [RepeatFieldAtPoints]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputField** (ShaderGraphNode) | — |
| **Size** (Vector3) | Distance between the repetitions for each axis. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

