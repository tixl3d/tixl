# KeepColors

*in [Lib.numbers.color](README.md)*

Collects colors into a list, inserting the newest color at the front.

While AddColorToList is true, the current Color is added on every update. The list is truncated to MaxLength.

See also: [PickColorFromList], [CombineColorLists]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Color** (Vector4) | — |
| **AddColorToList** (Boolean) | While true, Color is prepended to the list on every update. |
| **MaxLength** (Int32) | Maximum number of colors kept (1…100000). Older colors are dropped. |
| **Reset** (Boolean) | Clears the list. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Collections.Generic.List`1[System.Numerics.Vector4] |

