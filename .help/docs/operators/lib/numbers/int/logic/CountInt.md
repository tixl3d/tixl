# CountInt

*in [Lib.numbers.int.logic](README.md)*

Counts up or down by Delta each time it is triggered.

While TriggerIncrement is true, Delta is added on every evaluated frame unless OnlyCountChanges is enabled. TriggerReset (and the first evaluation) set the counter to DefaultValue.

AKA: counter, accumulate

See also: [HasIntChanged], [RandomChoiceIndex]
Also check out the [HowToAnimate] tutorial.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **TriggerIncrement** (Boolean) | — |
| **TriggerDecrement** (Boolean) | Subtracts Delta. Ignored while TriggerIncrement is true. |
| **TriggerReset** (Boolean) | — |
| **OnlyCountChanges** (Boolean) | Only count when a trigger changes from false to true, not on every frame it is true. |
| **Delta** (Int32) | — |
| **DefaultValue** (Int32) | — |
| **Modulo** (Int32) | If not 0, the counter wraps with this value. Negative counts stay negative. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Int32 |

