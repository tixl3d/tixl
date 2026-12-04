# OpticalFlow

*in [Lib.image.analyze](README.md)*

Computes a motion vector field from two successive frames, for instance to drive particles or distortions by movement.

The previous frame can be provided with [KeepPreviousFrame]. The motion vectors are stored in the red and green channels; the blue channel holds the magnitude of the motion.

The shader implements the Lucas-Kanade method (https://en.wikipedia.org/wiki/Lucas%E2%80%93Kanade_method) and is based on a Shadertoy implementation by mds2 (https://www.shadertoy.com/view/XlBcRV).

AKA: motion, flow, vectors

See also: [DetectMotion], [KeepPreviousFrame]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D Required) | The current frame. |
| **Image2** (Texture2D Required) | The previous frame, e.g. from [KeepPreviousFrame]. |
| **Lod** (Single) | Mipmap level of the input textures that is sampled. Higher values blur the result. |
| **VisualizeResult** (Boolean) | Draws the motion vectors as small lines for debugging. |
| **VisualizationScale** (Single) | Density of the visualization grid: higher values draw more, smaller cells. |
| **Amount** (Single) | Scales the magnitude of the detected motion. |
| **ClampRange** (Vector2) | Clamps and normalizes the results to avoid values that are too small or excessively large. |
| **OutputMethod** (Int32) | Signed outputs vectors in the range -1 to 1. GrayScale offsets them so that no motion is R 0.5, G 0.5, B 0. |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

