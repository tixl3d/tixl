# Ease

*in [Lib.numbers.float.process](README.md)*

Creates smooth eased transitions whenever the input value changes.

When Value changes, the output animates from its current value to the new one within Duration, using the selected easing curve such as cubic, exponential or back. This works best with input values that change in steps.

AKA: tween, transition

See also: [Damp], [Spring], [EaseKeys], [EaseVec2], [EaseVec3]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Value** (Single Required) | — |
| **Duration** (Single) | Length of the transition in bars, or in seconds when UseAppRunTime is enabled. |
| **UseAppRunTime** (Boolean) | Uses the application run time instead of the playback time. Transitions then continue while playback is paused. |
| **Direction** (Int32) | Which end of the transition is eased: In, Out or InOut. |
| **Interpolation** (Int32) | Shape of the easing curve. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Single |

