# BuildGradient

*in [Lib.numbers.color](README.md)*

Builds a gradient from a list of colors and an optional list of positions.

If Positions is empty, the colors are distributed evenly from 0 to 1. Otherwise color and position lists are paired by index and extra entries of the longer list are ignored.

See also: [DefineGradient], [SampleGradient], [BlendGradients]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Colors** (List`1) | — |
| **Positions** (List`1) | Normalized positions (0…1) for each color. Leave unconnected for even spacing. |
| **Interpolation** (Int32) | — |

## Outputs
| Name | Type |
|---|---|
| **OutGradient** | T3.Core.DataTypes.Gradient |

