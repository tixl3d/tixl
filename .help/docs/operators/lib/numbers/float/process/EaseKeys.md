# EaseKeys

*in [Lib.numbers.float.process](README.md)*

Overrides the interpolation between keyframes with an easing curve.

The Value input must be animated with keyframes. Between each pair of keyframes the output follows the selected easing curve instead of the curve's own interpolation. Keyframes with Constant interpolation keep their constant value.

See also: [Ease], [EaseVec2Keys], [EaseVec3Keys]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Value** (Single) | Animate this parameter with keyframes. Without animation the value is passed through. |
| **Direction** (Int32) | Which end of each segment is eased: In, Out or InOut. |
| **Interpolation** (Int32) | Shape of the easing curve. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Single |

