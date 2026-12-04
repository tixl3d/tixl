# Glow

*in [Lib.image.fx.stylize](README.md)*

Adds a glow to the incoming image using several blurred passes at reduced resolutions.

Use Threshold to limit the glow to bright content. [Bloom] is a faster and more versatile alternative.

AKA: glare, halo, bloom

See also: [Bloom], [MotionBlur], [DepthOfField], [ChromaticAbberation], [Grain], [Blur]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Texture** (Texture2D Required) | — |
| **Radius** (Single) | Controls how much the glow effect is blurred.<br/><br/>When heavily blurred, the effect consequently loses intensity. |
| **Intensity** (Single) | Controls the intensity of the glow. |
| **AmplifyCore** (Single) | Further controls the intensity of the glow effect. |
| **Threshold** (Single) | Controls the brightness of the image and helps to control which areas of the image are included in the effect. |
| **Color** (Vector4) | Colorizes the glow. |
| **Samples** (Single) | Controls the fidelity of the effect.<br/>Higher numbers create smoother results at the cost of rendering speed. |
| **BlendMode** (Int32) | Selects how the effect is blended into the image. |

## Outputs
| Name | Type |
|---|---|
| **ImgOutput** | T3.Core.DataTypes.Texture2D |
| **Output** | T3.Core.DataTypes.Command |

