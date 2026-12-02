# ColorGrade

*in [Lib.image.color](README.md)*

Grades an image with Lift (shadows), Gamma (mid-tones) and Gain (highlights) colors and an optional vignette.

Gray (0.5) colors are neutral. The alpha of each color amplifies its effect.

AKA: lift, gamma, gain, grading, LUT

Tips:
- Blend presets by hovering over them while holding the Alt key.
- Drag the color swatches vertically with the left and right mouse buttons to quickly adjust brightness and alpha.
- Add a [WaveForm] to visualize the image properties.

See also: [ColorGradeDepth], [AdjustColors]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Texture2d** (Texture2D Required) | — |
| **PreSaturate** (Single) | Saturation of the image before grading. 0 is grayscale, 1 is unchanged. |
| **Gain** (Vector4) | — |
| **Gamma** (Vector4) | — |
| **Lift** (Vector4) | — |
| **VignetteColor** (Vector4) | Color added to the gain toward the edges. Gray is neutral; the alpha amplifies the effect. |
| **VignetteRadius** (Single) | Size of the vignette. Negative values invert it. |
| **VignetteFeather** (Single) | — |
| **VignetteCenter** (Vector2) | — |
| **GenerateMipmaps** (Boolean) | — |
| **ClampResult** (Boolean) | Currently has no effect: the shader does not read this value. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

