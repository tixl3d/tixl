# ValuesToTexture2

*in [Lib.numbers.floats.process](README.md)*

Converts lists of float values into a float texture, remapping them from an input to an output range.

Each list becomes one row (Horizontal) or column (Vertical). Lists shorter than the longest one are padded with NaN.

See also: [ValuesToTexture], [CurvesToTexture]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Values** (List`1) | — |
| **InputRange** (Vector2) | X: value that maps to OutputRange.X. Y: value that maps to OutputRange.Y. |
| **Clamp** (Boolean) | Limits values to the input range. GainAndBias is only applied when enabled. |
| **GainAndBias** (Vector2) | X: gain, Y: bias. Only used when Clamp is enabled. |
| **OutputRange** (Vector2) | — |
| **Direction** (Int32) | Horizontal: one row per list. Vertical: one column per list. |

## Outputs
| Name | Type |
|---|---|
| **ValuesTexture** | T3.Core.DataTypes.Texture2D |

