# FindKeyframes

*in [Lib.numbers.anim.utils](README.md)*

Returns time and value of keyframes of an animated parameter of another operator (experimental).

Connect any output of the animated operator to AnimatedOp. This can be useful for interactive setups that set the playback time.

See also: [SetKeyframes], [SetPlaybackTime]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Mode** (Int32) | - Index: Returns the keyframe with index IndexOrTime.<br/>- Nearest: Returns the keyframe closest to time IndexOrTime.<br/>- SampleAndDistance: Returns the curve value at time IndexOrTime and the time offset to the closest keyframe. |
| **IndexOrTime** (Single) | — |
| **WrapIndex** (Boolean) | — |
| **OpIndex** (Int32) | Selects one of the operators connected to AnimatedOp. |
| **CurveIndex** (Int32) | Index of the animation curve across all animated parameters of the operator (a Vec3 parameter has three curves). |
| **AnimatedOp** (Single Required) | — |

## Outputs
| Name | Type |
|---|---|
| **Time** | System.Single |
| **Value** | System.Single |
| **KeyframeCount** | System.Int32 |

