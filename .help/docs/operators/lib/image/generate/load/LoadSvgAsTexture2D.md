# LoadSvgAsTexture2D

*in [Lib.image.generate.load](README.md)*

Rasterizes an SVG vector file into a texture.

The SVG is converted into pixels when loaded, so animating its parameters is slow.

AKA: svg, vector, illustrator

See also: [LoadImage]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Path** (String) | — |
| **Resolution** (Int2) | Output resolution. If width or height is 0, the image is scaled preserving the aspect ratio. If both are 0, the requested resolution height is used. Ignored if UseViewBox is enabled. |
| **UseViewBox** (Boolean) | Uses the view box size of the SVG (multiplied by Scale) as resolution instead of Resolution. |
| **Scale** (Single) | Scale factor applied to the view box size of the SVG. Only used if UseViewBox is enabled. |
| **SplitToLayers** (Boolean) | Renders only the layers within SelectLayerRange. |
| **SelectLayerRange** (Int2) | First and last layer index to render if SplitToLayers is enabled.<br/>E.g. 0,1 renders the first two layers; 1,5 renders the layers 1 to 5. |

## Outputs
| Name | Type |
|---|---|
| **Texture** | T3.Core.DataTypes.Texture2D |

