# AudioReverb

*in [Lib.io.audio](README.md)*

Adds a reverb to the audio flowing through it.

Everything wired into Input shares the effect: the routing [AudioBus] gives this node its own submix with a DX8 reverb insert. Volume folds into the contained sources like a [CombineAudio]. Unwiring fades the reverb tail out instead of cutting it.

Mix blends the wet signal in (0 = dry), Time is the decay in seconds, HighFreqRatio controls how quickly highs decay relative to lows (lower = darker tail).

Like every node in the audio graph, this is only heard once the chain reaches an [AudioBus] that is itself being evaluated — pinned to an output window, or wired into the render chain. A chain that ends nowhere is silent.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Input** (AudioGraphNode) | Audio sources or audio graph nodes to process. |
| **Volume** (Single) | Gain folded into all contained sources. 1 keeps the level unchanged. |
| **Mix** (Single) | Wet level from 0 (dry) to 1, mapped to -96..0 dB. |
| **Time** (Single) | Decay time in seconds, clamped to 0.001..3. |
| **HighFreqRatio** (Single) | Decay time of high frequencies relative to the overall decay, clamped to 0.001..0.999. Lower values give a darker tail. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.AudioGraphNode |

