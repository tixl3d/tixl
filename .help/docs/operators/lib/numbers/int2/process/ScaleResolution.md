# ScaleResolution

*in [Lib.numbers.int2.process](README.md)*

Scales an Int2 resolution by separate X and Y factors.

Results are truncated to whole pixels.

See also: [ScaleSize], [MakeResolution], [Int2]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Resolution** (Int2) | — |
| **Factor** (Vector2) | — |
| **ClampToValidTextureSize** (Boolean) | Keeps width and height between 1 and 16384, the valid range for textures. |

## Outputs
| Name | Type |
|---|---|
| **Size** | T3.Core.DataTypes.Vector.Int2 |

