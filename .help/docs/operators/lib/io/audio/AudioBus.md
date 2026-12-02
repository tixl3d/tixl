# AudioBus

*in [Lib.io.audio](README.md)*

Output of the audio processing graph. Collects the audio sources wired into it (recursively, through [CombineAudio]s) and routes them into a bus under the operator mixer, with a master Volume.

Wire Result into your render command chain so it is evaluated each frame. The Level output meters the bus's summed signal (before the master Volume) for reactive control — e.g. wire it through a [DuckAudioLevel] into another bus's Volume.

With AutoCollectClips enabled, [AudioClip]s in the same composition whose AudioReference isn't wired anywhere also route through this bus — no wiring needed. Only one bus per composition should auto-collect.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Input** (AudioGraphNode) | Audio sources or audio graph nodes to route into this bus. |
| **Volume** (Single) | Master volume of the bus. The Level output is measured before this volume. |
| **AutoCollectClips** (Boolean) | Also routes [AudioClip]s of this composition whose AudioReference isn't wired anywhere through this bus. Only one bus per composition should auto-collect. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Command |
| **Level** | System.Single |

