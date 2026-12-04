# Tint

*in [Lib.image.color](README.md)*

Maps the dark and bright tones of an image to two colors.

This is a simple way for subtle color corrections and for a wide variety of conversions like grayscale or threshold effects.

AKA: duotone, colorize, monochrome

See also: [RemapColor], [AdjustColors]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Texture2d** (Texture2D Required) | — |
| **Amount** (Single) | The strength of the effect. If fully applied the image will lose its original color information and only the brightness information will be used to blend between the two color parameters.<br/>Negative colors will reverse the effect. |
| **MapBlackTo** (Vector4) | Dark colors will become this color.<br/><br/>Tip: You can use the alpha channel to create a masking effect. |
| **MapWhiteTo** (Vector4) | Light colors become this color. |
| **Exposure** (Single) | A factor that is applied before using the brightness. This can be useful to constrain HDR colors with levels above 1 into the mapped range. |
| **ChannelWeights** (Vector4) | A helper to apply different weights to the input image color channels. This can be useful for creating more natural grayscale conversions or to only use the alpha channel. |
| **GainAndBias** (Vector2) | Applies gain (X) and bias (Y) to the brightness before mapping it to the two colors. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

