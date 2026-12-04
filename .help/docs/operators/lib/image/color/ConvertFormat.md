# ConvertFormat

*in [Lib.image.color](README.md)*

Copies a texture into another texture format.

This can be used to speed up video rendering or to fix texture formats that are not supported by other operators like [PlayVideo]. For fast video export use the B8G8R8A8_UNorm format.

AKA: format, pixelformat

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Texture2d** (Texture2D Required) | — |
| **Format** (Format) | — |
| **GenerateMipMaps** (Boolean) | — |
| **ScaleFactor** (Single) | Experimental: scales the size of the resulting texture. The image is not resampled but cropped from the upper left corner. |
| **Enable** (Boolean) | If disabled, the input texture is passed through unchanged. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

