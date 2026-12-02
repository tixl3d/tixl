# Bloom

*in [Lib.image.fx.blur](README.md)*

Adds a glow around bright areas of the image. A more versatile and faster version of [Glow].

It uses a downsampling and blurring cascade to create multiple blurred copies of the image and then combines these layers additively while applying a gradient.

AKA: glare, halo, glow

Tips:
- Try the presets and check the documentation of the parameters.
- Use [ToneMapping] to clamp or compress the result.

See also: [MotionBlur], [DepthOfField], [ChromaticAbberation], [Glow], [Grain], [Blur]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D Required) | — |
| **Intensity** (Single) | The overall intensity. Values below 1 are hardly noticeable. |
| **ColorWeights** (Vector4) | Colors to calculate the initial luminance used for the glow. This can be useful for limiting the effect on certain colors.<br/>The default values are the NTSC perception of color channels.<br/><br/>Reducing the alpha channel blends these colors to gray. |
| **Threshold** (Single) | Limits the glow to brighter areas. |
| **GlowGradient** (Gradient) | Can be used to colorize or shape the glow. It is multiplied onto each blur level, with the more blurred levels on the right.<br/><br/>Tips:<br/>- You can also adjust the brightness above 1 (hold Ctrl while dragging the brightness slider) to amplify levels like the core. |
| **GainAndBias** (Vector2) | This can be used to shape the distribution of the blur kernels<br/><br/>Lower curves focus on the core, higher curves on the blurred parts.<br/><br/>Many settings cause artifacts, but when used subtly can be very useful for crafting a look. |
| **MaxLevels** (Int32) | The number of blur levels applied. The maximum is 12 (which should be enough for most resolutions).<br/><br/>In most scenarios you wouldn't adjust this, but in edge scenarios, it might help to optimize performance or craft special looks. |
| **Blur** (Single) | Offsets the blur amount. This might be useful to craft looks (e.g. to limit the glow spread).<br/><br/>But it will cause noticeable artifacts. |
| **Clamp** (Boolean) | Clamps the blur levels before combining them. This gives a slightly different look.<br/><br/>It does not clamp the result. Use [ToneMapping] for that. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Texture2D |

