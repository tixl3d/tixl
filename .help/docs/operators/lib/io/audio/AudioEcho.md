# AudioEcho

*in [Lib.io.audio](README.md)*

Adds an echo/delay to the audio flowing through it.

Everything wired into Input shares the effect: the routing [AudioBus] gives this node its own submix with a DX8 echo insert. Volume folds into the contained sources like a [CombineAudio]. Unwiring fades the echo tail out instead of cutting it.

Mix blends the wet signal in (0 = dry), Delay is the echo time in seconds, Feedback controls how much each repeat feeds back (higher = more repeats), and PingPong alternates the repeats between left and right.

Like every node in the audio graph, this is only heard once the chain reaches an [AudioBus] that is itself being evaluated — pinned to an output window, or wired into the render chain. A chain that ends nowhere is silent.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Input** (AudioGraphNode) | Audio sources or audio graph nodes to process. |
| **Volume** (Single) | Gain folded into all contained sources. 1 keeps the level unchanged. |
| **Mix** (Single) | Wet/dry mix from 0 (dry) to 1 (wet only). |
| **Delay** (Single) | Echo time in seconds, clamped to 0.001..2. |
| **Feedback** (Single) | Amount fed back into the delay, clamped to 0..0.99. Higher values produce more repeats. |
| **PingPong** (Boolean) | Alternates the repeats between the left and right channel. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.AudioGraphNode |

