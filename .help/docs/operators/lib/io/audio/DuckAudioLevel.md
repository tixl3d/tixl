# DuckAudioLevel

*in [Lib.io.audio](README.md)*

Converts a level signal into a smoothed ducking gain.

While Level (wire it from an [AudioLevel] tap) exceeds Threshold, Gain dips toward 1 − Amount with the Attack ramp and recovers to 1 with the Release ramp. Wire Gain into the Volume of a [CombineAudio] or [AudioBus] to duck one signal under another — e.g. music under a voice-over.

The smoothing follows real time, not the timeline.

Tips:
- The metered level trails the audible signal by about a frame; for ducking this is inaudible.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Level** (Single) | Input level, usually from an [AudioLevel] or [AudioBus] Level output. |
| **Threshold** (Single) | Level above which ducking starts. The reduction grows as the level rises from Threshold to 1. |
| **Amount** (Single) | Maximum reduction from 0 (none) to 1 (silence). |
| **Attack** (Single) | Smoothing time in seconds while ducking down. |
| **Release** (Single) | Smoothing time in seconds while recovering. |
| **GainAndBias** (Vector2) | Shapes the response curve (knee) between Threshold and full level. Components are clamped to 0..1. |

## Outputs
| Name | Type |
|---|---|
| **Gain** | System.Single |

