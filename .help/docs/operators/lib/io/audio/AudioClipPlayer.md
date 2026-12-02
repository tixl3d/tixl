# AudioClipPlayer

*in [Lib.io.audio](README.md)*

Plays timeline [AudioClip]s. With AutoCollect on (default) it plays every [AudioClip] in the same composition — no wiring needed. You can also wire specific [AudioClip] outputs into it for explicit control.

Unlike the editor's built-in auto-play, this op drives playback through the graph, so it also works for nested compositions and exported projects — insert it into your render command chain (e.g. via a [Group]) so it's evaluated each frame.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **AudioClips** (Command) | Optional: wire specific [AudioClip] outputs here to play only those. Leave empty and use AutoCollect to play all clips in the composition. |
| **AutoCollect** (Boolean) | When on (default), play every [AudioClip] in this composition, wired or not. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

