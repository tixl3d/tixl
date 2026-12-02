# Remap

*in [Lib.numbers.float.adjust](README.md)*

Remaps a value from an input range to an output range. Optionally applies bias and gain, clamping, or modulo.

AKA: map, fit, rescale, range

See also: [Lerp], [RemapFloatList], [SmoothStep]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Value** (Single) | — |
| **RangeInMin** (Single) | Input value that maps to RangeOutMin. |
| **RangeInMax** (Single) | Input value that maps to RangeOutMax. |
| **RangeOutMin** (Single) | — |
| **RangeOutMax** (Single) | — |
| **GainAndBias** (Vector2) | X: gain, Y: bias. Shapes the curve for values inside the input range. 0.5, 0.5 keeps it linear. |
| **Mode** (Int32) | Normal: no limits, values outside the input range extrapolate.<br/>Clamped: the result is limited to the output range.<br/>Modulo: the result wraps by the size of the output range. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Single |

