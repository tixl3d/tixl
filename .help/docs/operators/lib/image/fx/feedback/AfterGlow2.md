# AfterGlow2

*in [Lib.image.fx.feedback](README.md)*

Creates an afterglow effect that leaves fading, blurred trails behind moving images.

AKA: trails, echo, persistence, ghosting

See also: [FluidFeedback], [AdvancedFeedback], [AdvancedFeedback2], [MotionBlur], [Glow], [Bloom]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D) | — |
| **DecayRate** (Single) | How quickly the trails fade to black. Higher values fade faster. |
| **GlowImpact** (Single) | Brightness of the image accumulated into the trails each frame. |
| **BlurAmount** (Single) | Blur size of the image that is accumulated into the trails each frame. |
| **Color** (Vector4) | Tints the trails. |
| **OrgColor** (Vector4) | Tints the original image before the trails are added. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |
| **CombinedLayers** | T3.Core.DataTypes.Command |

