# ChromaticDistortion

*in [Lib.image.fx.distort](README.md)*

Simulates lens distortion with chromatic aberration, which blurs and splits colors towards the outer edges of the image.

AKA: lens, fringe, barrel, rgbsplit

See also: [ChromaticAbberation], [MotionBlur], [DepthOfField], [Glow], [Grain], [Blur]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Texture2d** (Texture2D Required) | — |
| **Center** (Vector2) | Offsets the center of the effect. |
| **Size** (Single) | Controls the length of the radial blur and color split. |
| **Colorize** (Single) | Blends from a plain radial blur (0) to a rainbow color split (1). |
| **Distort** (Single) | Controls the intensity of the lens distortion. |
| **DistortOffset** (Single) | Scales the distance used for the distortion. Adjust it to fix unwanted effects at the edges when using Distort. |
| **ScaleImage** (Single) | Uniformly scales the image without cutting the edges. |
| **SampleCount** (Int32) | Number of samples (rounded to even, max 100). Higher numbers create smoother results at the cost of rendering speed. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

