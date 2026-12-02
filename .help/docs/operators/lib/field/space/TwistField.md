# TwistField

*in [Lib.field.space](README.md)*

Twists the incoming field around the given axis.

This works best for small shapes near the origin. Space deformations break the Lipschitz continuity of the field. Lower StepFactor if the raymarched result shows artifacts.

It needs an incoming field like [BoxSDF] or [TorusSDF]. Render the result with [RaymarchField] and inspect it with [VisualizeFieldDistance].

See also: [BendField], [RepeatPolar]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputField** (ShaderGraphNode Required) | — |
| **Amount** (Single) | Twist angle in degrees per world unit. |
| **Axis** (Int32) | Axis around which the field is twisted. |
| **StepFactor** (Single) | Multiplies the resulting distance. Values below 1 reduce raymarching artifacts but need more steps. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

