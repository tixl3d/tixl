# SetBpm

*in [Lib.numbers.anim.vj](README.md)*

Overrides the BPM rate of the playback.

This interferes with playback and animation speed. Use it only where the BPM rate comes from an external source like MIDI or OSC, e.g. in VJ sets.

See also: [GetBpm], [AbletonLinkSync]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **SubGraph** (Command Required) | — |
| **BpmRate** (Single) | — |
| **TriggerUpdate** (Boolean) | — |

## Outputs
| Name | Type |
|---|---|
| **Commands** | T3.Core.DataTypes.Command |

