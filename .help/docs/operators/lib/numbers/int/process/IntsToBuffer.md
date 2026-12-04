# IntsToBuffer

*in [Lib.numbers.int.process](README.md)*

Internal helper. Writes the connected integers into a constant buffer for shaders.

The buffer size is padded to multiples of 4 ints (16 bytes).

AKA: upload, constant buffer

See also: [IntListToBuffer], [FloatsToBuffer]

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Graphics.Compat.Buffer |

