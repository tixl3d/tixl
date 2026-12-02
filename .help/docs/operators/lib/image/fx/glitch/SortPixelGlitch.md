# SortPixelGlitch

*in [Lib.image.fx.glitch](README.md)*

Creates glitch streaks by smearing pixels along rows or columns, starting at areas that pass a brightness threshold.

AKA: pixelsort, datamosh, streak

See also: [GlitchDisplace], [GlitchQuick], [MotionBlur], [DepthOfField], [ChromaticAbberation], [Glow], [Grain], [Blur]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Texture2d** (Texture2D Required) | — |
| **Vertical** (Boolean) | — |
| **ScanHighlights** (Boolean) | — |
| **Threshold** (Single) | — |
| **Extend** (Single) | — |
| **BackgroundColor** (Vector4) | — |
| **StreakColor** (Vector4) | — |
| **GradientBias** (Single) | — |
| **ScatterThreshold** (Single) | — |
| **Offset** (Single) | — |
| **ScatterOffset** (Single) | — |
| **AddGrain** (Single) | — |
| **MaxSteps** (Single) | — |
| **FadeStreaks** (Single) | — |
| **LumaBias** (Single) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

