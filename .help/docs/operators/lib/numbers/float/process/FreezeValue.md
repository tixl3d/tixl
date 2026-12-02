# FreezeValue

*in [Lib.numbers.float.process](README.md)*

Holds the input value depending on the Freeze input.

This can be useful for building interactive features like stopwatches. The second output gives the difference between the current and the frozen value.

AKA: hold, sampleandhold, latch

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Value** (Single Required) | — |
| **Freeze** (Boolean) | — |
| **Mode** (Int32) | FreezeWhileTrue: the output stops changing while Freeze is true.<br/>UpdateWhenSwitchingToTrue: the value is captured each time Freeze switches to true and held otherwise. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Single |
| **DeltaSinceFreeze** | System.Single |

