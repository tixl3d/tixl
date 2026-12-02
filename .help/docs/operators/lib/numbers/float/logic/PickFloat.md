# PickFloat

*in [Lib.numbers.float.logic](README.md)*

Picks one of the connected float inputs by index.

The index wraps around, so it can count up continuously.

AKA: switch, select, choose

See also: [PickFloatFromList], [BlendValues]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **FloatValues** (Single Required) | — |
| **Index** (Int32) | Selects which of the connected values is output. Wraps around the number of connections. |

## Outputs
| Name | Type |
|---|---|
| **Selected** | System.Single |

