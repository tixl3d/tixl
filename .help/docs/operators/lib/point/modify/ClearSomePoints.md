# ClearSomePoints

*in [Lib.point.modify](README.md)*

Overrides a random fraction of points with separators to insert gaps into lines.

The buffer size stays the same.

See also: [FilterPoints], [SelectPoints]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Points** (BufferWithViews Required) | — |
| **Ratio** (Single) | Fraction of points that are cleared (0...1). |
| **Seed** (Int32) | — |
| **Repeat** (Int32) | Repeats the random pattern after this many hash values. 0 disables repetition. |
| **Resolution** (Int32) | Number of consecutive points that share the same random decision. Must be at least 1. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.BufferWithViews |

