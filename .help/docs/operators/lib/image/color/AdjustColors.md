# AdjustColors

*in [Lib.image.color](README.md)*

Adjusts exposure, contrast, brightness, hue and saturation of an image and can add a colorize tint and a vignette.

AKA: levels, brightness, contrast, saturation, hue

See also: [ColorGrade], [ColorGradeDepth], [HSE], [Tint]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Texture2d** (Texture2D Required) | — |
| **Colorize** (Vector4) | Maps bright and mid tones toward this color and the darks toward its complementary hue. The alpha controls the amount; 0 disables the effect. |
| **Saturation** (Single) | — |
| **Hue** (Single) | Hue rotation in degrees. |
| **Contrast** (Single) | — |
| **Exposure** (Single) | — |
| **Brightness** (Single) | — |
| **PreventClamping** (Vector2) | Softly compresses bright values instead of clipping them.<br/>X: size of the blend range below the clipping point.<br/>Y: how far above 1 values are compressed. |
| **Vignette** (Single) | Darkens the image toward the edges. 0 disables the vignette. |
| **OrangeTeal** (Single) | Brightness of the complementary color used for the darks. Only used if Colorize alpha is above 0. |
| **Background** (Vector4) | Color blended behind transparent areas of the result. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

