# KeepFloatValues

*in [Lib.numbers.floats.process](README.md)*

Builds a list of recent float values, e.g. as history buffer.

While AddValueToList is true, the current value is inserted at the start of the list on every update and the oldest value is dropped.

AKA: history, buffer, delay

See also: [SetFloatListValue]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Value** (Single) | — |
| **AddValueToList** (Boolean) | — |
| **BufferLength** (Int32) | Number of entries in the list. |
| **Reset** (Boolean) | Clears the list and refills it with DefaultValue. |
| **DefaultValue** (Single) | Value used to fill the list after a reset or when it grows. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Collections.Generic.List`1[System.Single] |

