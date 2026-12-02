# StarGlowStreaks

*in [Lib.image.fx.stylize](README.md)*

Renders star-shaped glow streaks from bright areas of the incoming image.

Use Threshold to limit which areas create streaks. Also check out the presets.

AKA: starglow, glint, lensflare, sparkle, cross

See also: [Glow], [Bloom], [LightRaysFx]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D Required) | — |
| **Color** (Vector4) | — |
| **Range** (Single) | Length of the streaks. |
| **Brightness** (Single) | — |
| **Threshold** (Single) | — |
| **BlendMode** (Int32) | — |
| **OriginalColor** (Vector4) | Multiplied with the original image. |
| **Quality** (Int32) | Experimental. 0 = best quality, 7 = lowest quality.<br/>Lower qualities sample lower mip levels and should be cheaper. They require GenerateMips to be enabled on the RenderTarget of the incoming image. |
| **GlareModes** (Int32) | Shape of the streaks: Diagonals, Cross, Star, Horizontal or Vertical. |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

