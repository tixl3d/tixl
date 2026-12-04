# ImageLevels

*in [Lib.image.analyze](README.md)*

Overlays a graph of the RGB and alpha values of the pixels along a line through the image.

The line is defined by Center and Rotation; the graph is drawn next to it. Useful to check gradients, clipping and HDR values.

See also: [CompareImages], [WaveForm]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Texture2d** (Texture2D Required) | — |
| **Center** (Vector2) | Position of the sampled line. |
| **Rotation** (Single) | Rotation of the sampled line in degrees. |
| **Width** (Single) | Height of the graph area. |
| **Range** (Vector2) | The value range shown in the graph area. Increase the upper value to inspect HDR values above 1. |
| **ShowOriginal** (Single) | Opacity of the input image behind the graph. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

