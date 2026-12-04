# SmoothStep

*in [Lib.numbers.float.process](README.md)*

Remaps a value between Min and Max to a smooth 0 to 1 transition.

Outputs 0 for values below Min, 1 for values above Max, and an S-shaped smootherstep curve in between.

AKA: smootherstep, fade, ease

See also: [Remap], [Sigmoid], [Damp]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Min** (Single) | Input value where the output is 0. |
| **Max** (Single) | Input value where the output is 1. |
| **Value** (Single) | — |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Single |

