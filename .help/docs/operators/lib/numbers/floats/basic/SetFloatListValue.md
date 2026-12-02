# SetFloatListValue

*in [Lib.numbers.floats.basic](README.md)*

Sets, adds to or multiplies a value in a float list.

The change is applied in place to the incoming list on every update while TriggerSet is true, so in Add or Multiply mode the effect accumulates each frame.

See also: [PickFloatFromList], [KeepFloatValues]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Mode** (Int32) | Set: replace the entry with Value.<br/>Add: add Value to the entry.<br/>Multiply: multiply the entry with Value. |
| **TriggerSet** (Boolean) | The change is only applied while this is true. |
| **FloatList** (List`1) | — |
| **Index** (Int32) | Index of the entry to change; wraps around the list length. -2 changes all entries; other negative values change nothing. |
| **Value** (Single) | — |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Collections.Generic.List`1[System.Single] |

