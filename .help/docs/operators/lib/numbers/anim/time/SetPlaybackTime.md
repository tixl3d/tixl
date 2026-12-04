# SetPlaybackTime

*in [Lib.numbers.anim.time](README.md)*

Moves the playhead to the given time.

This can be useful in complex VJ setups. Setting the playback time frequently can interfere with user interactions like editing keyframes. Playback must be running for this operator to work.

See also: [FindKeyframes]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **SubGraph** (Command Required) | — |
| **TimeInBars** (Single) | — |
| **TriggerMode** (Int32) | — |
| **Enabled** (Boolean) | — |
| **ShowLogMessages** (Boolean) | — |

## Outputs
| Name | Type |
|---|---|
| **Commands** | T3.Core.DataTypes.Command |

