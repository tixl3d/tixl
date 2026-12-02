# Lerp

*in [Lib.numbers.float.process](README.md)*

Blends linearly between two values.

AKA: mix, interpolate, blend

See also: [BlendValues] (more values), [Remap] (blend between ranges)

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **A** (Single) | — |
| **B** (Single) | — |
| **F** (Single) | Blend factor: 0 outputs A, 1 outputs B. Values outside 0 to 1 extrapolate unless Clamp is enabled. |
| **Clamp** (Boolean) | Limits F to the range 0 to 1. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Single |

