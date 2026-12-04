# RyojiPattern2

*in [Lib.image.generate.pattern](README.md)*

Generates animated patterns inspired by the work of Ryoji Ikeda by recursively subdividing the image into smaller segments.

This version offers more options than [RyojiPattern1].

AKA: ikeda, glitch, data, barcode

See also: [SinForm], [ZollnerPattern], [FraserGrid], [Raster], [CheckerBoard], [RyojiPattern1]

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
| **HighlightSeed** (Int32) | — |
| **Splits** (Vector2) | — |
| **SplitB** (Vector2) | — |
| **SplitC** (Vector2) | — |
| **SplitProbability** (Vector2) | — |
| **ScrollSpeed** (Vector2) | — |
| **ScrollProbability** (Vector2) | — |
| **ScrollOffset** (Single) | — |
| **Padding** (Vector2) | — |
| **Seed** (Single) | — |
| **Resolution** (Int2) | — |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

