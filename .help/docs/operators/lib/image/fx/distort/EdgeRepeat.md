# EdgeRepeat

*in [Lib.image.fx.distort](README.md)*

Keeps a band of the image and stretches its edge pixels outward on both sides.

Pixels outside the band repeat the pixels at its border, creating streaks perpendicular to the band.

AKA: smear, streak, extrude

Tips:
- Explore the presets.
- Works well with [Dither].

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D Required) | — |
| **Fill** (Vector4) | Multiplied with the image inside the band. |
| **Background** (Vector4) | Multiplied with the stretched pixels outside the band. |
| **LineColor** (Vector4) | Color of the lines at the band edges. |
| **Center** (Vector2) | Center of the band. |
| **Width** (Single) | Half width of the unaltered band. |
| **Rotation** (Single) | Angle of the band in degrees. |
| **LineThickness** (Single) | Thickness of the band edge lines. 0 hides them. |
| **Resolution** (Int2) | — |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

