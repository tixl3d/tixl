# HSE

*in [Lib.image.color](README.md)*

Shifts the hue and adjusts saturation and exposure of an image.

The hue shift can be varied per pixel by the green channel of FxTexture.

AKA: hue, saturation, exposure

See also: [AdjustColors]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Texture2d** (Texture2D Required) | — |
| **Hue** (Single) | Hue shift in full turns: 1 rotates the hue once around the color wheel. |
| **FxTexture** (Texture2D) | Optional texture whose green channel is added to the hue shift. |
| **Saturation** (Single) | Multiplies the saturation. 0 is grayscale. |
| **Exposure** (Single) | Multiplies the brightness. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

