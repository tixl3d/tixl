# ConvertColors

*in [Lib.image.color](README.md)*

Converts the colors of an image between RGB and the OKLab or LCh color spaces.

Working in these perceptual color spaces allows effects like smooth hue shifts or perceptually even brightness changes; convert back to RGB afterwards.

Tips:
- For precise round trips between color spaces, set OutputFormat to a 32-bit float format.

AKA: colorspace, oklab, lch

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Texture2d** (Texture2D Required) | — |
| **Mode** (Int32) | — |
| **GenerateMipmaps** (Boolean) | — |
| **OutputFormat** (Format) | Texture format of the result. Use a float format to keep negative and high-precision values. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

