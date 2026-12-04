# BlendValues

*in [Lib.numbers.float.process](README.md)*

Blends between a number of connected values with a float index.

The integer part of F selects a value, the fractional part blends towards the next one. F wraps around, so the last value blends back to the first.

See also: [Lerp], [PickFloat]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Values** (Single Required) | — |
| **F** (Single) | Position in the list of values, e.g. 1.5 blends halfway between the second and third value. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Single |

