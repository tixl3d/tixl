# RyojiPattern1

*in [Lib.image.generate.pattern](README.md)*

Generates animated patterns inspired by the work of Ryoji Ikeda by recursively subdividing the image into smaller segments.

Check the presets and the example. For a version with more options see [RyojiPattern2].

AKA: ikeda, glitch, data, barcode

See also: [SinForm], [ZollnerPattern], [FraserGrid], [Raster], [CheckerBoard], [RyojiPattern2]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D) | — |
| **Background** (Vector4) | — |
| **Foreground** (Vector4) | — |
| **MixOriginal** (Single) | — |
| **Contrast** (Single) | — |
| **ForgroundRatio** (Single) | — |
| **Highlight** (Vector4) | — |
| **HighlightProbability** (Single) | — |
| **HighlightSeed** (Single) | — |
| **Iterations** (Single) | — |
| **Splits** (Vector2) | — |
| **SplitProbability** (Vector2) | — |
| **ScrollSpeed** (Vector2) | — |
| **ScrollProbability** (Vector2) | — |
| **Padding** (Vector2) | — |
| **Seed** (Single) | — |
| **Resolution** (Int2) | — |
| **GenerateMipmaps** (Boolean) | — |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

