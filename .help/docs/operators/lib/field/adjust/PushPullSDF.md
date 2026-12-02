# PushPullSDF

*in [Lib.field.adjust](README.md)*

Makes the incoming SDF volume thinner or thicker by adding a constant to its distance.

Positive Amount values shrink the shape, negative values grow it and round its edges. An optional AmountField modulates the offset per position, which can be used for displacement effects.

See also: [AbsoluteSDF], [NoiseDisplaceSDF]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **SdfField** (ShaderGraphNode Required) | — |
| **AmountField** (ShaderGraphNode) | Optional field whose red channel is multiplied with Amount and added to the distance.<br/><br/>This breaks the Lipschitz continuity of the field and can cause raymarching artifacts. |
| **Amount** (Single) | Distance added to the field. Positive values shrink the shape, negative values grow it. |
| **StepScale** (Single) | Only used with a connected AmountField: the resulting distance is divided by 1 + StepScale to reduce raymarching artifacts. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

