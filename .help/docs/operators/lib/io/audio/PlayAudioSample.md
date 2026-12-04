# PlayAudioSample

*in [Lib.io.audio](README.md)*

Plays an audio file as a triggered sample, with an optional ADSR envelope.

AudioReference is the primary output: wire it into an [AudioBus], directly or through a [CombineAudio], and the sampler becomes an ordinary source in the audio graph — group volume, effect inserts and ducking all apply to it, and Volume (envelope included) is folded in as its gain. Evaluating that output is also what drives playback, so no other connection is needed.

Left unwired, the sampler plays through the operator mixer as before; Result must then be routed into a command chain so the operator is evaluated. Panning and Speed always stay with the player — the graph has no equivalent for them.

PlayAudio triggers the sample and StopAudio ends it. In Gate mode the sample plays while PlayAudio stays true; in Trigger mode a single-frame pulse plays it through. With UseEnvelope on, the Envelope vector is attack, decay, sustain and release, and the sample keeps playing until the envelope has faded out. Speed changes pitch along with tempo.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **AudioFile** (String) | — |
| **PlayAudio** (Boolean) | — |
| **StopAudio** (Boolean) | Stops playback and resets the position to the beginning. |
| **PauseAudio** (Boolean) | — |
| **Volume** (Single) | The master volume level of the audio (0.0 = silent, 1.0 = full volume, >1.0 = amplified) |
| **Mute** (Boolean) | When enabled, mutes the audio output without stopping playback |
| **Panning** (Single) | Stereo panning position (-1.0 = left, 0.0 = center, 1.0 = right) |
| **Speed** (Single) | Playback speed multiplier (1.0 = normal speed, affects pitch) |
| **Seek** (Single) | Seek to a normalized position in the audio file (0.0 = start, 1.0 = end) |
| **TriggerMode** (Int32) | Gate plays while PlayAudio stays true. Trigger starts the sample on a rising edge (a one-frame pulse is enough) and lets it play until it ends, StopAudio fires, or the envelope finishes. |
| **Duration** (Single) | Optional playback duration in seconds for Trigger mode. 0 or less plays the full sample. |
| **UseEnvelope** (Boolean) | When enabled, applies the Envelope input to modulate amplitude |
| **Envelope** (Vector4) | ADSR envelope applied to amplitude when UseEnvelope is enabled |

## Outputs
| Name | Type |
|---|---|
| **AudioReference** | T3.Core.DataTypes.AudioGraphNode |
| **Result** | T3.Core.DataTypes.Command |
| **IsPlaying** | System.Boolean |
| **GetLevel** | System.Single |

