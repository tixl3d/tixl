# FastBlur

*in [Lib.image.fx.blur](README.md)*

Blurs the image with much better quality and speed than [Blur], but only allows controlling the blur amount through the number of levels.

This effect uses the Marius Bjørge / Masaki Kawase dual-filtering method. It recursively downsamples and then upsamples the image using a 9-tap tent kernel, which gives a smooth gaussian-like result at very low cost.

AKA: gaussian, kawase, soften

See also: [Blur], [Bloom], [ChromaBlur]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D Required) | — |
| **MaxLevels** (Int32) | The number of downsampling levels. Each level roughly doubles the blur radius. The maximum is 12. 0 picks the number of levels automatically from the image resolution. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Texture2D |

