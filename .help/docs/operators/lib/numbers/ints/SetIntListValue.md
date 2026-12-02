# SetIntListValue

*in [Lib.numbers.ints](README.md)*

Modifies an entry of an int list while TriggerSet is true.

The incoming list is changed in place, so the change persists and also affects other operators using the same list.

See also: [SetFloatListValue], [PickIntFromList]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Mode** (Int32) | Set replaces the entry, Add adds Value to it, Multiply multiplies it by Value. |
| **TriggerSet** (Boolean) | Applies the change on every frame while true. |
| **IntList** (List`1) | — |
| **Index** (Int32) | Entry to change; wraps around the list length. -2 applies to all entries; other negative values do nothing. |
| **Value** (Int32) | — |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Collections.Generic.List`1[System.Int32] |

