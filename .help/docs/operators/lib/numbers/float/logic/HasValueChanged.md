# HasValueChanged

*in [Lib.numbers.float.logic](README.md)*

Tests whether the incoming value has changed by more than a threshold since the last frame and outputs the result as a boolean.

Also outputs the change since the last frame (Delta) and the absolute change at the last hit (DeltaOnHit).

AKA: changed, trigger, onchange

See also: [HasValueIncreased], [HasValueDecreased], [IsGreater]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Value** (Single) | — |
| **Threshold** (Single) | Minimum change since the last frame to count as a hit. |
| **Mode** (Int32) | Changed: any change in either direction.<br/>Increased: only increases.<br/>Decreased: only decreases. |
| **MinTimeBetweenHits** (Single) | Minimum time in bars between two hits. |
| **PreventContinuedChanges** (Boolean) | Off: only the first frame of a continuing change is a hit.<br/>On: every frame with a change is a hit (limited by MinTimeBetweenHits). |

## Outputs
| Name | Type |
|---|---|
| **HasChanged** | System.Boolean |
| **Delta** | System.Single |
| **DeltaOnHit** | System.Single |

