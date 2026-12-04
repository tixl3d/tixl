# SmoothValues

*in [Lib.numbers.floats.process](README.md)*

Smooths a list of values by averaging each value with its following neighbors.

See also: [DampFloatList]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Input** (List`1) | — |
| **WindowSize** (Int32) | Number of following entries averaged with each value, clamped to 1 to 10. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Collections.Generic.List`1[System.Single] |

