# KeepPreviousFrame

*in [Lib.image.use](README.md)*

Keeps a copy of the incoming image so the previous frame can be compared with the current one.

On each update the incoming texture is copied into one of two internal buffers that are swapped every time. CurrentFrame outputs the latest copy, PreviousFrame the copy from the update before. This is needed for effects that compare successive frames, like [OpticalFlow] or [DetectMotion].

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **ImageA** (Texture2D Required) | — |
| **Keep** (Boolean) | If disabled, the buffers are not updated and both outputs keep their last textures. |

## Outputs
| Name | Type |
|---|---|
| **PreviousFrame** | T3.Core.DataTypes.Texture2D |
| **CurrentFrame** | T3.Core.DataTypes.Texture2D |

