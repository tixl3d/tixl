# OKLChToColor

*in [Lib.numbers.color](README.md)*

Creates an RGBA color from OKLCh values.

OKLCh is a perceptual color space: changing the hue keeps the perceived brightness constant, which makes it well suited for color palettes and hue animations.

AKA: oklab, lch

See also: [HSBToColor], [HSLToColor]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Hue** (Single) | Normalized hue: 0…1 is a full color circle. |
| **Saturation** (Single) | OKLCh chroma. |
| **Brightness** (Single) | OKLCh lightness. |
| **Alpha** (Single) | — |
| **UseGamma** (Boolean) | — |
| **IntensityBoost** (Single) | Multiplies the RGB channels. Values above 1 produce HDR colors. |

## Outputs
| Name | Type |
|---|---|
| **Color** | System.Numerics.Vector4 |

