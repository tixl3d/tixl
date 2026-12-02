# RepeatFieldLimit

*in [Lib.field.space](README.md)*

Repeats the incoming field a limited number of times along one axis.

It needs an incoming field like [BoxSDF] or [TorusSDF]. Render the result with [RaymarchField] and inspect it with [VisualizeFieldDistance].

See also: [RepeatAxis], [RepeatField3]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputField** (ShaderGraphNode) | — |
| **Axis** (Int32) | Defines along which axis the field is to be repeated |
| **Size** (Single) | Distance between the repetitions. |
| **Start** (Single) | Index of the first repetition, usually 0 or negative. |
| **Stop** (Single) | Index of the last repetition. Start 0 and Stop 3 give four copies in positive direction. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

