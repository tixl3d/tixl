# SetKeyframes

*in [Lib.numbers.anim.utils](README.md)*

Records keyframes into an animated parameter of another operator.

Connect any output of the animated operator to AnimatedOp; the target parameter must already be animated. Keys are written at the current time.

See also: [FindKeyframes]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **TriggerSet** (Boolean) | Writes a keyframe when switching to true, e.g. connected to [AudioReaction] WasHit. |
| **TriggerClear** (Boolean) | — |
| **Value** (Single Relevant) | Value written to the keyframe. |
| **OpIndex** (Int32) | Selects one of the operators connected to AnimatedOp. |
| **CurveIndex** (Int32) | Index of the animation curve across all animated parameters of the operator. |
| **AnimatedOp** (Single Required) | Output of the operator to write into. Its parameter must be animated. |

## Outputs
| Name | Type |
|---|---|
| **CurrentValue** | System.Single |

