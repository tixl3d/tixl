# ColorGradeDepth

*in [Lib.image.color](README.md)*

Grades an image with Lift, Gamma and Gain colors like [ColorGrade], and additionally tints it by a gradient based on the distance from the camera.

Requires the depth buffer of the [RenderTarget] that rendered the image. This allows effects like atmospheric haze where far objects get a different color than close ones.

AKA: fog, haze, depth, grading

See also: [ColorGrade], [SetFog], [DepthBufferAsGrayScale]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Texture2d** (Texture2D Required) | — |
| **PreSaturate** (Single) | Saturation of the image before grading. 0 is grayscale, 1 is unchanged. |
| **Gain** (Vector4) | — |
| **Gamma** (Vector4) | — |
| **Lift** (Vector4) | — |
| **VignetteColor** (Vector4) | — |
| **VignetteRadius** (Single) | — |
| **VignetteFeather** (Single) | — |
| **VignetteCenter** (Vector2) | — |
| **DepthBuffer** (Texture2D Required) | The depth buffer output of the [RenderTarget] that rendered the image. |
| **Gradient** (Gradient) | Color added to the gain depending on the depth. Gray (0.5) is neutral; the alpha amplifies the effect. |
| **GradientDepthRange** (Vector2) | Scene distances from the camera mapped to the start and end of the gradient. |
| **CamNearFarClip** (Vector2) | Near and far clip planes of the camera. Must match the camera settings for correct depth values. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

