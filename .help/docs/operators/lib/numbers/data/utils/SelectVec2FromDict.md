# SelectVec2FromDict

*in [Lib.numbers.data.utils](README.md)*

Reads a Vec2 from a float dictionary, e.g. from OSC input.

SelectX picks the key of the X component. The Y component is taken from the next key in alphabetical order.

See also: [SelectVec3FromDict], [SelectFloatFromDict]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **DictionaryInput** (Dict`1 Required) | — |
| **SelectX** (String) | Key of the X component. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Numerics.Vector2 |

