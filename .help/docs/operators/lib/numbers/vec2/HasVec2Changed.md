# HasVec2Changed

*in [Lib.numbers.vec2](README.md)*

Returns true when the distance between the incoming Vector2 and its value on the previous frame exceeds Threshold.

The Delta output gives the change since the previous frame.

See also: [HasVec3Changed], [HasValueChanged]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Value** (Vector2 Required) | — |
| **Threshold** (Single) | — |
| **MinTimeBetweenHits** (Single) | Minimum time in seconds between two detected changes. |
| **PreventContinuedChanges** (Boolean) | — |

## Outputs
| Name | Type |
|---|---|
| **HasChanged** | System.Boolean |
| **Delta** | System.Numerics.Vector2 |

