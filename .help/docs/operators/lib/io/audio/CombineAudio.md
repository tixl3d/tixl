# CombineAudio

*in [Lib.io.audio](README.md)*

Combines audio sources into one reference and applies a Volume that folds into every source it contains.

Wire audio sources (or nested combines) into the input and route the output into an audio bus. With AutoCollectClips enabled, unwired audio sources of the same composition — [AudioClip]s and the sound of [VideoClip]s and [PlayVideo]s — join the group implicitly — inheriting the group volume, taps and effects like wired sources. Only one op per composition should auto-collect. Part of the audio processing graph.

Like every node in the audio graph, this is only heard once the chain reaches an [AudioBus] that is itself being evaluated — pinned to an output window, or wired into the render chain. A chain that ends nowhere is silent.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Input** (AudioGraphNode) | Audio sources or nested audio graph nodes to combine. |
| **Volume** (Single) | Gain folded into all contained sources. 1 keeps the level unchanged. |
| **AutoCollectClips** (Boolean) | Unwired [AudioClip]s of this composition join the group implicitly, inheriting its volume, taps and effects. Only one op per composition should auto-collect. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.AudioGraphNode |

