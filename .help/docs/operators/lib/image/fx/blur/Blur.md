# Blur

*in [Lib.image.fx.blur](README.md)*

Blurs the incoming image.

AKA: gaussian, soften, defocus

See also: [FastBlur], [DirectionalBlur], [BlurWithMask], [Bloom], [MotionBlur], [DepthOfField]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D Required) | — |
| **Size** (Single) | Blur radius in percent of the image size. |
| **Samples** (Single) | Number of samples on each side per pass. Higher values are smoother but slower. |
| **Offset** (Single) | Added to the RGB of the result. |
| **Opacity** (Single) | Multiplies the RGB of the result. |
| **Resolution** (Int2) | Overrides the output resolution. |
| **Wrap** (TextureAddressMode) | Defines how pixels beyond the image border are sampled. |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

