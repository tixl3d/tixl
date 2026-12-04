# KeepStrings

*in [Lib.string.list](README.md)*

Collects incoming strings into a list each time InsertTrigger is true.

This can be used to build a history of messages, e.g. from network inputs. It also outputs the insertion time of each entry.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **NewString** (String Relevant) | — |
| **InsertTrigger** (Boolean) | Adds the current NewString while true. |
| **MaxCount** (Int32) | Maximum number of kept strings, clamped to 0..10000. |
| **ClearTrigger** (Boolean) | Clears the list and resets itself. |
| **OnlyOnChanges** (Boolean) | Only adds NewString if it differs from the previously received string. |
| **InsertMode** (Int32) | Append: adds to the end and removes the oldest entries.<br/>Insert: adds to the beginning and removes entries at the end.<br/>Overwrite: fills the list, then overwrites entries in a cycle.<br/>UseIndex: writes at Index, or appends if Index is beyond the list end. |
| **Index** (Int32 Relevant) | Write position for UseIndex mode. Wraps at MaxCount. |

## Outputs
| Name | Type |
|---|---|
| **Strings** | System.Collections.Generic.List`1[System.String] |
| **InsertTimes** | System.Collections.Generic.List`1[System.Single] |
| **Count** | System.Int32 |

