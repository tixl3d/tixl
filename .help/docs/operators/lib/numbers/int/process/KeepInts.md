# KeepInts

*in [Lib.numbers.int.process](README.md)*

Records incoming integer values into a list of fixed length.

New values are inserted at index 0 and older ones are pushed back; values beyond BufferLength are dropped.

AKA: history, buffer, record

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Value** (Int32) | — |
| **AddValueToList** (Boolean) | Inserts Value on every frame while true. |
| **BufferLength** (Int32) | Number of entries, 1 to 100000. |
| **Reset** (Boolean) | Clears the list (refilled with 0). |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Collections.Generic.List`1[System.Int32] |

