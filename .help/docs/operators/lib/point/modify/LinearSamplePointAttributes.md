# LinearSamplePointAttributes

*in [Lib.point.modify](README.md)*

Modifies point attributes from the channels of an image sampled along the point index instead of the point position.

Variation of [AttributesFromImageChannels]: the first point samples the left edge of the image and the last point the right edge.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **GPoints** (BufferWithViews Required) | — |
| **Brightness** (Int32) | — |
| **BrightnessFactor** (Single) | — |
| **BrightnessOffset** (Single) | — |
| **Red** (Int32) | — |
| **RedFactor** (Single) | — |
| **RedOffset** (Single) | — |
| **Green** (Int32) | — |
| **GreenFactor** (Single) | — |
| **GreenOffset** (Single) | — |
| **Blue** (Int32) | — |
| **BlueFactor** (Single) | — |
| **BlueOffset** (Single) | — |
| **Mode** (Int32) | — |
| **TranslationSpace** (Int32) | — |
| **RotationSpace** (Int32) | — |
| **Texture** (Texture2D Required) | — |
| **Strength** (Single) | — |
| **StrengthFactor** (Int32) | — |

## Outputs
| Name | Type |
|---|---|
| **OutBuffer** | T3.Core.DataTypes.BufferWithViews |

