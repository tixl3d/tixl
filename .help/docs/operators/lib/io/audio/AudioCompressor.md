# AudioCompressor

*in [Lib.io.audio](README.md)*

Adds a compressor to the audio flowing through it, evening out dynamics.

Everything wired into Input shares the effect: the routing [AudioBus] gives this node its own submix with a DX8 compressor insert. Volume folds into the contained sources like a [CombineAudio].

Threshold is the linear level (like the meter ops) above which compression kicks in, Ratio how strongly levels above it are reduced, Attack/Release the reaction times in seconds, and MakeupGainDb boosts the compressed result back up.

Like every node in the audio graph, this is only heard once the chain reaches an [AudioBus] that is itself being evaluated — pinned to an output window, or wired into the render chain. A chain that ends nowhere is silent.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Input** (AudioGraphNode) | Audio sources or audio graph nodes to compress. |
| **Volume** (Single) | Gain folded into all contained sources. 1 keeps the level unchanged. |
| **Threshold** (Single) | Linear level (0..1) above which compression starts. 0 maps to -60 dB. |
| **Ratio** (Single) | Compression ratio, clamped to 1..100. 1 means no compression. |
| **Attack** (Single) | Attack time in seconds, clamped to 0.0001..0.5. |
| **Release** (Single) | Release time in seconds, clamped to 0.05..3. |
| **MakeupGainDb** (Single) | Gain in dB applied after compression, clamped to -60..60. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.AudioGraphNode |

