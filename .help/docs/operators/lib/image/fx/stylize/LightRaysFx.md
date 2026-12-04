# LightRaysFx

*in [Lib.image.fx.stylize](README.md)*

Adds volumetric light rays (god rays) that streak radially from a point through bright areas of the image.

Based on "Simpler God Rays" by akufishi, extended by Newemka.

AKA: godrays, volumetric, sunbeams, crepuscular

See also: [Glow], [Bloom], [StarGlowStreaks]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D Required) | — |
| **TextureFX** (Texture2D Relevant) | Optional texture to add variation to the light rays.<br/>It is multiplied with the rays. |
| **Direction** (Vector2) | Origin of the rays. (0,0) is the image center. |
| **Samples** (Int32) | — |
| **Length** (Single) | Length of the rays relative to the distance from the origin. |
| **RayColor** (Vector4) | — |
| **Decay** (Single) | Exponent for the falloff along the rays. Higher values make them shorter. |
| **ApplyFXToBackground** (Single) | Also multiplies the original image with TextureFX. |
| **Amount** (Single) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

