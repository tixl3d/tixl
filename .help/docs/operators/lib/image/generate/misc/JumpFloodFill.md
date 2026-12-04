# JumpFloodFill

*in [Lib.image.generate.misc](README.md)*

Generates a distance field from the alpha channel of an image using the jump flooding algorithm.

AKA: sdf, distancefield, voronoi, jfa

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D) | — |
| **MaxIterationCount** (Int32) | Upper limit for the number of jump flood passes. |

## Outputs
| Name | Type |
|---|---|
| **ImageOutput** | T3.Core.DataTypes.Texture2D |

