# KeepBoolean

*in [Lib.numbers.bool.process](README.md)*

Holds a boolean value depending on the Freeze input.

The TimeSinceFreeze output returns the time since Freeze last switched to true.

AKA: latch, sample, hold

See also: [FlipFlop], [CacheBoolean]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Value** (Boolean Relevant) | — |
| **Freeze** (Boolean Relevant) | — |
| **Mode** (Int32) | - FreezeWhileTrue: Passes Value through while Freeze is false and holds it while Freeze is true.<br/>- UpdateWhenSwitchingToTrue: Samples Value only when Freeze switches from false to true. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Boolean |
| **TimeSinceFreeze** | System.Single |

