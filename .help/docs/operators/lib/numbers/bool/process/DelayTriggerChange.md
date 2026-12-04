# DelayTriggerChange

*in [Lib.numbers.bool.process](README.md)*

Delays the change of a boolean flag.

This can be used for interactions where a value needs to stay true for a minimum duration. In DelayTrue mode it switches to true immediately but delays switching back to false. This is not a queue: frequent changes within the delay duration can be filtered out.

AKA: monoflop

See also: [DelayBoolean]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Trigger** (Boolean Required) | — |
| **DelayDuration** (Single) | — |
| **Mode** (Int32) | — |
| **TimeMode** (Int32) | — |

## Outputs
| Name | Type |
|---|---|
| **DelayedTrigger** | System.Boolean |
| **RemainingTime** | System.Single |

