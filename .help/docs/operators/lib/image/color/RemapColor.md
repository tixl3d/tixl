# RemapColor

*in [Lib.image.color](README.md)*

Replaces the colors of an image with a gradient based on their brightness.

This can emulate adjustment curves (with spline gradient interpolation), level adjustments or color cycling effects. The gradient's alpha becomes the output alpha unless DontColorAlpha is enabled.

AKA: gradientmap, colorramp, lut, curves

See also: [Tint]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D) | — |
| **Gradient** (Gradient) | — |
| **Mode** (Int32) | UseGrayScale: maps the average RGB brightness to the gradient.<br/>IndividualChannels: maps each channel separately to the matching channel of the gradient. |
| **Exposure** (Single) | Multiplies the brightness before the gradient lookup. |
| **GainAndBias** (Vector2) | Applies gain (X) and bias (Y) to the brightness before the gradient lookup. |
| **Cycle** (Single) | Offsets the gradient lookup. Animate it for color cycling. |
| **WrapMode** (TextureAddressMode) | How the gradient is sampled outside the 0 to 1 range. |
| **DontColorAlpha** (Boolean) | Keeps the alpha computed from the input instead of using the gradient alpha. |
| **Resolution** (Int2) | — |
| **Repeat** (Single) | Number of gradient repetitions over the brightness range. Use WrapMode to define how it repeats. |
| **GradientSteps** (Int32) | Number of samples used to convert the gradient into a texture. |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

