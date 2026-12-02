# GetImageBrightness

*in [Lib.image.analyze](README.md)*

Computes the average brightness of an image and outputs it as a float.

The brightness of each pixel is the mean of its RGB channels multiplied by alpha. The operator must be part of the evaluated graph to update.

## Outputs
| Name | Type |
|---|---|
| **Update** | T3.Core.DataTypes.Command |
| **Brightness** | System.Single |

