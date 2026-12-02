# WaveForm

*in [Lib.image.analyze](README.md)*

Overlays a waveform and a vectorscope to visualize the brightness and color distribution of an image.

The waveform plots the distribution of the red, green and blue values of each image column (values above 1 are shown in the upper half). The vectorscope shows hue as angle and saturation as distance from the center. Both are common tools for color correction.

AKA: scope, vectorscope

See also: [ImageLevels], [CompareImages], [ColorGrade]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **EffectTexture** (Texture2D) | Image to analyze. |
| **Height** (Single) | Height of the waveform area. |
| **Opacity** (Single) | — |
| **DimBackground** (Single) | Darkens the image behind the overlays. |
| **ColorIntensity** (Single) | Brightness of the plotted samples. |
| **ShowVectorscope** (Boolean) | — |
| **EnlargeVectorScopeCenter** (Single) | Magnifies the center of the vectorscope to show low saturations in more detail. |
| **OverrideSize** (Int2) | — |
| **VectorScopePosition** (Vector2) | — |

## Outputs
| Name | Type |
|---|---|
| **ImgOutput** | T3.Core.DataTypes.Texture2D |

