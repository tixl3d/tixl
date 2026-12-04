# RepeatAxis

*in [Lib.field.space](README.md)*

Repeats the incoming field infinitely along one axis.

It needs an incoming field like [BoxSDF] or [TorusSDF]. Render the result with [RaymarchField] and inspect it with [VisualizeFieldDistance].

See also: [RepeatFieldLimit], [RepeatField3], [RepeatPolar]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputField** (ShaderGraphNode) | — |
| **Size** (Single) | Distance between the repetitions. |
| **Axis** (Int32) | — |
| **Mirror** (Boolean) | Mirrors every other repetition, which avoids seams for shapes that are not symmetric. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

