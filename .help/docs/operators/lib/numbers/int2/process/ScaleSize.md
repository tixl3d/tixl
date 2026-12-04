# ScaleSize

*in [Lib.numbers.int2.process](README.md)*

Scales an Int2 resolution by a uniform factor and an optional per-axis Stretch.

Results are truncated to whole pixels and are not clamped.

See also: [ScaleResolution], [MakeResolution], [Int2]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputSize** (Int2) | — |
| **Stretch** (Vector2) | Additional factor for width (X) and height (Y). |
| **Scale** (Single) | — |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Vector.Int2 |

