# Floor

*in [Lib.numbers.float.adjust](README.md)*

Removes the fractional part of a value.

The value is cast to an integer, so it is truncated towards zero: 2.7 becomes 2, but -2.7 becomes -2 (not -3). Values beyond the 32-bit integer range are not handled.

AKA: truncate, int

See also: [Round], [Ceil]

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Single |

