# Steps

*in [Lib.image.fx.stylize](README.md)*

Quantizes the brightness of the input image into a number of steps that are colored with gradients. The steps can be shaded and animated.

AKA: posterize, quantize, contour, isolines, terraces

See also: [DetectEdges], [DistortAndShade], [Displace], [FakeLight]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D Required) | — |
| **Count** (Single) | Number of brightness steps. |
| **Bias** (Single) | Shifts the distribution of the steps towards dark or bright values. |
| **Offset** (Single) | Shifts the steps in units of one step. Animate it with Repeat enabled for moving bands. |
| **Highlight** (Vector4) | Color blended over the step at HighlightIndex, using its alpha. |
| **HighlightIndex** (Int32) | Index of the step that is blended with the Highlight color. |
| **Ramp** (Gradient) | Color of each step, picked by its index from left to right. |
| **Edge** (Gradient) | Blended over each step from its start (left) to its end (right), useful for shading the step edges. |
| **SmoothRadius** (Single) | — |
| **UseSuperSampling** (Boolean) | Renders 4 samples per pixel to smooth the step edges. |
| **Repeat** (Boolean) | Wraps the steps around instead of clamping, so animating Offset cycles them endlessly. |
| **Resolution** (Int2) | — |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

