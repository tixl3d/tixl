# IntListToBuffer

*in [Lib.numbers.int.process](README.md)*

Converts a list of integers into a structured GPU buffer with one int per element.

Outputs nothing if the list is empty.

AKA: upload, int buffer

See also: [IntsToBuffer], [UploadToGpu]

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.BufferWithViews |

