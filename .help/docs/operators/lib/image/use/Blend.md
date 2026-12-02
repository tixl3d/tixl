# Blend

*in [Lib.image.use](README.md)*

Blends one image on top of another with a blend mode like normal, screen or multiply.

To cross-fade between several images use [BlendImages].

AKA: composite, layer, mix, over, screen, multiply

See also: [BlendImages], [BlendWithMask], [Combine3Images]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **ImageA** (Texture2D Required) | The background image. Defines the resolution of the output. |
| **ColorA** (Vector4) | Color multiplied with ImageA. |
| **ImageB** (Texture2D Required) | The image blended on top of the background image. |
| **ColorB** (Vector4) | Color multiplied with ImageB. Its alpha can be used to fade out the image.<br/><br/>Consider connecting a [SampleGradient]. |
| **BlendMode** (Int32) | How the colors of ImageB are combined with ImageA. |
| **AlphaMode** (Int32) | Various modes for how the alpha channels are combined. |
| **NormalForUpperHalf** (Boolean) | If used with blend modes other than normal, that blend mode will only be used if the alpha channel is below 0.5.<br/>Above that, the image will be fully blended with normal mode.<br/><br/>As an example: If blended with Screen mode...<br/>- Alpha = 0.0: none of the image will be visible<br/>- Alpha = 0.5: the image will be fully visible with screen mode<br/>- Alpha = 1.0: the image will be fully visible with normal mode<br/><br/> |
| **ScaleMode** (Int32) | — |
| **GenerateMips** (Boolean) | Generates mipmap levels. |
| **Resolution** (Int2) | Overrides the output resolution. If 0, the resolution of ImageA is used. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

