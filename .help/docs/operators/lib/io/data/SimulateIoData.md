# SimulateIoData

*in [Lib.io.data](README.md)*

Replays one or more recorded DataClips so MidiInput and OscInput operators react identically to live hardware. Use case: tweak audio reactions, midi mappings, and animations against a captured live performance without the original devices plugged in.

Clips is a multi-input — wire as many LoadDataClip.Clip outputs as you want; each gets its own source-time cursor and event dispatch.

Toggle Enabled to mute the simulation.

Does NOT trigger Variation/Snapshot surface controllers — those need the active composition state to be reproducible across sessions, which is outside this op's scope.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Clips** (DataClip) | DataClips to replay. Connect multiple LoadDataClip.Clip outputs here; each is dispatched independently. |
| **Enabled** (Boolean) | When false, no events are dispatched. Useful for A/B-comparing simulated vs live input. |

## Outputs
| Name | Type |
|---|---|
| **Execute** | T3.Core.DataTypes.Command |

