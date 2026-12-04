# HasTimeChanged

*in [Lib.numbers.anim.time](README.md)*

Returns true when the selected time jumped forward or backward by more than Threshold since the last frame.

This can detect scrubbing back in the timeline or looping. The DeltaTime output returns the time difference to the last frame.

AKA: DidTimeChange, rewind

See also: [HasValueChanged]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Threshold** (Single) | Minimal time change in the selected time unit to count as a change. |
| **Mode** (Int32) | - DidRewind: Time decreased.<br/>- DidAdvanced: Time increased.<br/>- DidChange: Time increased or decreased.<br/>- DidAdvancedWithMotionBlur: Like DidAdvanced, but ignores the additional motion blur render passes. |
| **WhichTime** (Int32) | — |

## Outputs
| Name | Type |
|---|---|
| **HasChanged** | System.Boolean |
| **DeltaTime** | System.Single |

