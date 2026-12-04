# DirectionalBlur

*in [Lib.image.fx.blur](README.md)*

Blurs the incoming image along a direction.

The angle and strength can be modulated per pixel with an FxTextures image:
R - Angle
G - Strength

Using an effects texture, especially one that is a blurred version of the input image, is particularly interesting.

AKA: motion, streak, smear

See also: [Blur], [MotionBlur]
Also check out the [HowToUseImageEffects] tutorial.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D Required) | — |
| **Size** (Single) | — |
| **Samples** (Single) | Number of samples on each side. Higher values are smoother but slower. |
| **Angle** (Single) | Blur direction in degrees. |
| **FxTextures** (Texture2D) | Optional image whose red channel rotates and green channel scales the blur per pixel. |
| **FxAngleFactor** (Single) | Rotation in units of 360 degrees per unit of the FxTextures red channel. |
| **FxSizeFactor** (Single) | Scales the size by (1 + FxSizeFactor * green) of the FxTextures. |
| **RefinementPass** (Boolean) | — |
| **RefinementSamples** (Int32) | — |
| **RefineSizeFactor** (Single) | — |
| **Wrap** (TextureAddressMode) | — |
| **Resolution** (Int2) | — |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

