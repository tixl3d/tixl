# AudioToneGenerator

*in [Lib.io.audio](README.md)*

Generates a tone (sine, square, saw, triangle or noise) with an ADSR envelope as an audio-graph source.

Wire AudioReference into an [AudioBus] (directly or through a [CombineAudio]) to route and mix it — it only sounds while connected to an evaluated bus. A pulse on Trigger plays the tone for Duration; in Gate mode the tone sounds while Trigger is true.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Trigger** (Boolean) | In Trigger mode a rising edge plays the tone for Duration. In Gate mode the tone sounds while this is true. |
| **Frequency** (Single) | Tone frequency in Hz, clamped to 20..20000. 0 or less uses 440 Hz. |
| **Duration** (Single) | Length of a triggered tone in seconds. 0 or less sustains indefinitely. Ignored in Gate mode. |
| **Volume** (Single) | — |
| **Mute** (Boolean) | — |
| **Panning** (Single) | Stereo position from -1 (full left) to 1 (full right). |
| **WaveformType** (Int32) | — |
| **TriggerMode** (Int32) | Gate: the tone sounds while Trigger is true.<br/>Trigger: a rising edge on Trigger plays the tone for Duration. |
| **Envelope** (Vector4) | ADSR envelope: X = attack, Y = decay, W = release in seconds; Z = sustain level 0..1.<br/>Invalid values fall back to 0.01, 0.1, 0.7 and 0.3. |

## Outputs
| Name | Type |
|---|---|
| **AudioReference** | T3.Core.DataTypes.AudioGraphNode |
| **Result** | T3.Core.DataTypes.Command |
| **IsPlaying** | System.Boolean |
| **GetLevel** | System.Single |

