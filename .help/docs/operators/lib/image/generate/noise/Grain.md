# Grain

*in [Lib.image.generate.noise](README.md)*

Adds animated pixel noise similar to analog TV noise or film grain.

AKA: noise, film, static, dither

Tips:
- The effect is cheap to render, but it strongly reduces the efficiency of video and image compression: video streams and files can lose quality or require more bandwidth and storage.

See also: [MotionBlur], [DepthOfField], [ChromaticAbberation], [Glow], [Blur]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D) | — |
| **Amount** (Single) | Controls the intensity of the image noise. |
| **Color** (Single) | Saturation of the noise.<br/>0: monochromatic noise.<br/>5: colored noise as in old TV sets. |
| **Exponent** (Single) | — |
| **Brightness** (Single) | — |
| **Animate** (Single) | Speed of the animation.<br/>Low values can look like noise in liquids, high values (50 and above) like TV static or film grain. |
| **RandomPhase** (Single) | — |
| **Scale** (Single) | Changes the size of the generated noise pattern / pixels. |
| **CleanMode** (Boolean) | Removes stripes that become visible at large scales. |
| **Resolution** (Int2) | Can be used to override the default render size. |
| **GenerateMipmaps** (Boolean) | Generates mipmaps. This improves quality if the grain is applied to a surface rendered at different distances and angles, e.g. a TV screen during a camera fly-through. |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

