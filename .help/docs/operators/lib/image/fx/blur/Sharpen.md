# Sharpen

*in [Lib.image.fx.blur](README.md)*

Sharpens the incoming image by amplifying the brightness difference to its neighboring pixels.

Tips:
- Combined with feedback and blur it can create reaction-diffusion patterns. See [ReactionDiffusionExample].

See also: [Blur], [DetectEdges]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D Required) | — |
| **SampleRadius** (Single) | Distance of the neighbor samples in pixels.<br/>For normal image sharpening, small values are recommended (~1-3), larger radii are useful for more creative applications and image stylization. |
| **Strength** (Single) | — |
| **Clamping** (Boolean) | If enabled, the result is clamped to 0..1. This helps to keep feedback setups like reaction diffusion stable. |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

