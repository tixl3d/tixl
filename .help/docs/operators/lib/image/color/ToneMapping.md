# ToneMapping

*in [Lib.image.color](README.md)*

Converts high dynamic range (HDR) colors into the displayable 0 to 1 range while preserving details in highlights and shadows.

All modes except None set the alpha to 1.

AKA: tonemap, hdr, aces, filmic, agx

See also: [AdjustColors], [ColorGrade]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Texture2d** (Texture2D Required) | — |
| **Mode** (Int32) | The tone mapping curve. None only applies Exposure and gamma correction. |
| **CorrectGamma** (Boolean) | Applies a gamma correction with the Gamma value after tone mapping. |
| **Gamma** (Single) | Gamma used if CorrectGamma is enabled. The result is raised to the power of 1/Gamma. |
| **Scale** (Single) | Multiplies the colors before tone mapping. |
| **Exposure** (Single) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

