# DetectMotion

*in [Lib.image.analyze](README.md)*

Detects changes between successive frames of an image or video, for instance to drive effects by movement.

FrameDifference outputs the difference to the previous frame, MotionHistory accumulates differences over time, and OpticalFlow outputs motion vectors (see [OpticalFlow]).

See also: [RemoveStaticBackground], [KeepPreviousFrame]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **VideoTexture** (Texture2D Required) | — |
| **VideoFrameIndex** (Int32 Relevant) | Connect the frame index of a video whose frame rate differs from the render frame rate. The previous frame is then only updated when the index changes, which prevents flickering. |
| **Method** (Int32) | — |
| **BackgroundFade** (Single) | How quickly old motion fades out. Only used by MotionHistory. |
| **RemapColor** (Boolean) | Recolors the result by its brightness using RemapGradient. |
| **RemapGradient** (Gradient) | Gradient used if RemapColor is enabled. Can be used to increase contrast, reduce noise or key colors. |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

