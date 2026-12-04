# TimeDisplace

*in [Lib.image.fx.distort](README.md)*

Displaces the image in time: each pixel is taken from a different recent frame, selected by the brightness of a displacement map.

The incoming frames are kept in a texture array history buffer. Many inputs inherited from [Displace] currently have no effect.

AKA: slitscan, timewarp, echo

See also: [Displace], [AfterGlow2]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D Required) | — |
| **DisplaceMap** (Texture2D Required) | Its brightness (average of RGB) selects the frame offset per pixel. |
| **DisplaceMode** (Int32) | Currently ignored. |
| **Displacement** (Single) | Number of frames offset at full map brightness. |
| **DisplacementOffset** (Single) | Currently ignored. |
| **Twist** (Single) | Currently ignored. |
| **Shade** (Single) | Currently ignored. |
| **SampleRadius** (Single) | Currently ignored. |
| **DisplaceMapOffset** (Vector2) | Currently ignored. |
| **WrapMode** (TextureAddressMode) | — |
| **GenerateMips** (Boolean) | — |
| **RGSS_4xAA** (Boolean) | Currently ignored. |
| **TextureFiltering** (Filter) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

