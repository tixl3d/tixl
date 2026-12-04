# VideoClipPlayer

*in [Lib.io.video](README.md)*

Manages the playback and rendering of [VideoClip]s into a Texture.



## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **VideoClips** (Texture2D) | The [VideoClip]s the should be play with AutoCollect disabled. |
| **AutoCollect** (Boolean) | When enabled will scan the current composition for [VideoClips] and plays them back without the need for actually connecting them. |
| **ScaleMode** (Int32) | Selects the mode in which the plane should dynamically adapt to the aspect ratio of the viewport. |

## Outputs
| Name | Type |
|---|---|
| **ColorBuffer** | T3.Core.DataTypes.Texture2D |

