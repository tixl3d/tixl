# ValueToRate

*in [Lib.numbers.float.logic](README.md)*

Maps a value between 0 and 1 to one of the numbers in a list of rates.

The Rates string holds one number per line. Value 0 picks the first entry and values towards 1 pick the last; Value is clamped to that range. If the list is empty the result is 1.

Can also be used with [MockStrings] to select between other groups of numbers such as primes.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Value** (Single) | Selection between 0 (first rate) and 1 (last rate). |
| **Rates** (String) | One number per line, using . as decimal separator. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Single |

