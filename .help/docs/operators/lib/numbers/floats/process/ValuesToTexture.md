# ValuesToTexture

*in [Lib.numbers.floats.process](README.md)*

Converts lists of values into pixels of a float texture in real time.

Each pixel is computed as ((value + Offset) * Gain) ^ Pow, then shaped by GainAndBias where the result lies between 0 and 1. See the example of how this can be used to create audio reactive visualizers with [PlaybackFFT] and [LinearSamplePointAttributes].

See also: [ValuesToTexture2], [CurvesToTexture]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Values** (List`1) | One or more float lists. Each list becomes one row (Horizontal) or column (Vertical). |
| **Offset** (Single) | — |
| **Gain** (Single) | — |
| **Pow** (Single) | Exponent applied to each value. Values near 0 stop updating the texture. |
| **GainAndBias** (Vector2) | X: gain, Y: bias. Shapes results between 0 and 1 after Pow; values outside that range are left unchanged. 0.5 / 0.5 has no effect. |
| **Direction** (Int32) | Horizontal: one row per list. Vertical: one column per list. |

## Outputs
| Name | Type |
|---|---|
| **ValuesTexture** | T3.Core.DataTypes.Texture2D |

