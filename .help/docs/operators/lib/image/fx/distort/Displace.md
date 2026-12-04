# Displace

*in [Lib.image.fx.distort](README.md)*

Shifts the pixels of an image based on a displacement map.

Depending on DisplaceMode, the direction is taken from the brightness slope of the map, from its brightness alone, or from its red and green channels (like a normal or velocity map).

AKA: distort, warp, refract, offset

See also: [DistortAndShade], [TimeDisplace], [GlitchDisplace]
Also check out the [HowToUseImageEffects] tutorial.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D Required) | — |
| **DisplaceMap** (Texture2D Required) | The image controlling the displacement. |
| **DisplaceMode** (Int32) | IntensityGradient: Displaces along the brightness slope of the map.<br/>Intensity: Displaces vertically by the brightness.<br/>NormalMap / SignedNormalMap: Uses the red and green channels as direction. Both modes currently behave the same. |
| **Displacement** (Single) | Amount of displacement scaled by the strength of the map. Negative values invert the direction. |
| **DisplacementOffset** (Single) | Constant displacement along the computed direction. |
| **Twist** (Single) | Rotates the displacement direction in degrees. |
| **Shade** (Single) | Darkens areas with strong displacement. |
| **SampleRadius** (Single) | Distance of the slope samples in pixels of the map. Only used by IntensityGradient. |
| **DisplaceMapOffset** (Vector2) | Shifts the displacement map in UV space. |
| **WrapMode** (TextureAddressMode) | Defines how pixels beyond the image border are sampled. |
| **GenerateMips** (Boolean) | — |
| **RGSS_4xAA** (Boolean) | Renders the effect 4 times with rotated grid super sampling to reduce aliasing. |
| **TextureFiltering** (Filter) | — |
| **Resolution** (Int2 Required) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

