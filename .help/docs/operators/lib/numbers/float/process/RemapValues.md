# RemapValues

*in [Lib.numbers.float.process](README.md)*

Maps an input value to the Y component of the Vector2 pair whose X component is closest to it.

Connect one or more Vector2 values as lookup pairs (X: input, Y: output).

See also: [Remap], [ValueToRate]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputValue** (Single) | — |
| **InputAndOutputPairs** (Vector2 Required) | Lookup pairs. X is compared to InputValue, Y is output. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Single |

