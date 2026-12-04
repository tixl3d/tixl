# SampleGateFromDataClip

*in [Lib.io.data](README.md)*

Samples a note channel of a DataClip at the current time: Gate is true while a note interval is active, Velocity carries its raw velocity (0-127).

Use it to trigger visuals from notes in a [MidiClip] or recorded [LoadDataClip] without setting up [SimulateIoData] and [MidiInput]. Pick an interval channel (N…) — for CC curves and other tick channels use [SampleFloatFromDataClip].

WasHit is true for the frame in which a note starts - it fires even when a short note falls entirely between two frames, or a retrigger keeps Gate continuously true.

The sample time follows the playhead through the clip's timeline placement. Enable UseTimeOverride to sample at an explicit source time in seconds instead.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Clip** (DataClip Required) | The DataClip to sample, e.g. from [MidiClip] or [LoadDataClip]. |
| **Channel** (String) | The note channel to sample (N…). The dropdown lists all channels of the connected clip. |
| **OverrideTime** (Single) | Source time in seconds to sample at when UseTimeOverride is enabled. |
| **UseTimeOverride** (Boolean) | Sample at OverrideTime instead of following the playhead. |

## Outputs
| Name | Type |
|---|---|
| **Gate** | System.Boolean |
| **Velocity** | System.Single |
| **WasHit** | System.Boolean |

