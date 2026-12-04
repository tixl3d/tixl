# AudioClip

*in [Lib.io.audio](README.md)*

A timeline audio clip as an operator. Drop it on the timeline and it plays through the audio engine while the playhead is inside its time range — with all the standard clip interactions (drag, trim, split, snap, delete).

With AutoPlay on (default) the clip plays on its own, no [AudioClipPlayer] needed. Turn AutoPlay off to let an [AudioClipPlayer] (wired or AutoCollect) drive it instead.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Command** (Command) | Optional commands executed when the clip is evaluated. |
| **Path** (String) | Path to the audio file (.wav / .mp3 / .ogg). |
| **Volume** (Single) | Per-clip playback volume. |
| **Mute** (Boolean) | Silences this clip without removing it. |
| **AutoPlay** (Boolean) | When on (default) the clip plays itself, no [AudioClipPlayer] required. |
| **Display** (Int32) | Clip: an ordinary timeline block. Background image: renders full-timeline-width behind the tracks and designates this clip as the project's main soundtrack (FFT / export). |
| **Style** (Int32) | How the audio content is visualised. Spectrum is the FFT spectrogram; Waveform and Volume level are planned. |
| **Loop** (Boolean) | Repeats the clip's source range for as long as the clip lasts on the timeline. Loop borders are indicated in the clip. |

## Outputs
| Name | Type |
|---|---|
| **AudioReference** | T3.Core.DataTypes.AudioGraphNode |
| **TimeSlot** | T3.Core.DataTypes.Command |

