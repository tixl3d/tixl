# HasVec3Changed

*in [Lib.numbers.vec3](README.md)*

Returns true when any component of the incoming Vector3 changed by more than Threshold since the previous frame.

Delta gives the change since the previous frame, DeltaOnHit the absolute per-component change at the last detected hit.

See also: [HasVec2Changed], [HasValueChanged]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Value** (Vector3) | — |
| **Threshold** (Single) | — |
| **Mode** (Int32) | Changed: any component changed in either direction.<br/>Increased: any component increased.<br/>Decreased: any component decreased. |
| **MinTimeBetweenHits** (Single) | Minimum time in seconds between two detected changes. |
| **PreventContinuedChanges** (Boolean) | — |

## Outputs
| Name | Type |
|---|---|
| **HasChanged** | System.Boolean |
| **Delta** | System.Numerics.Vector3 |
| **DeltaOnHit** | System.Numerics.Vector3 |

