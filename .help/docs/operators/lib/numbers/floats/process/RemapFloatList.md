# RemapFloatList

*in [Lib.numbers.floats.process](README.md)*

Remaps a list of float values from an input range to an output range.

This operator is useful for scaling or normalizing lists of numbers. For example, it can map sensor readings from their raw range to a 0 to 1 range for use in animations.

AKA: scale, normalize, range, map

See also: [Remap]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **GainAndBias** (Vector2) | X: gain, Y: bias. Shapes the curve for values inside the input range. 0.5, 0.5 keeps it linear. |
| **FloatList** (List`1) | — |
| **Mode** (Int32) | Normal: values outside the input range extrapolate.<br/>Clamped: results are limited to the output range.<br/>Modulo: results wrap around within the output range. |
| **RangeInMax** (Single) | — |
| **RangeInMin** (Single) | — |
| **RangeOutMax** (Single) | — |
| **RangeOutMin** (Single) | — |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Collections.Generic.List`1[System.Single] |

