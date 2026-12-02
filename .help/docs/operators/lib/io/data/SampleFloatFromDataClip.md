# SampleFloatFromDataClip

*in [Lib.io.data](README.md)*

Samples one channel of a DataClip at the current time: the value of the last event at or before the playhead.

Use it to read CC curves, pitch bend, or recorded OSC values directly from a [MidiClip] or [LoadDataClip] output without setting up [SimulateIoData] and [MidiInput]. Values are raw (MIDI CC 0-127); remap downstream if a normalized range is needed.

WasHit is true for the frame in which the playhead crosses an event - useful for triggering because repeated events with identical values are invisible in Result.

The sample time follows the playhead through the clip's timeline placement. Enable UseTimeOverride to sample at an explicit source time in seconds instead, e.g. for procedural lookups.

For note on/off states use [SampleGateFromDataClip].

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Clip** (DataClip Required) | The DataClip to sample, e.g. from [MidiClip] or [LoadDataClip]. |
| **Channel** (String) | The channel to sample. The dropdown lists all channels of the connected clip. |
| **DefaultValue** (Single) | Value returned before the channel's first event, or when the channel is missing. |
| **OverrideTime** (Single) | Source time in seconds to sample at when UseTimeOverride is enabled. |
| **UseTimeOverride** (Boolean) | Sample at OverrideTime instead of following the playhead. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Single |
| **WasHit** | System.Boolean |

