# Compare

*in [Lib.numbers.float.logic](README.md)*

Compares two float values, outputting a boolean.

AKA: greater, less, equal

Tips:
- To output the min or max value of a set of floats, try [Clamp].

See also: [IsGreater]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Value** (Single) | — |
| **TestValue** (Single) | Value to compare input to. |
| **Mode** (Int32) | IsSmaller: Value < TestValue.<br/>IsEqual: the difference is smaller than Precision.<br/>IsLarger: Value > TestValue.<br/>IsNotEqual: the difference is at least Precision. |
| **Precision** (Single) | How close the inputs need to be to be considered equal. Only used in IsEqual and IsNotEqual modes. |

## Outputs
| Name | Type |
|---|---|
| **IsTrue** | System.Boolean |

