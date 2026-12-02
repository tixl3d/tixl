# SelectVec3FromDict

*in [Lib.numbers.data.utils](README.md)*

Reads a Vec3 from a float dictionary, e.g. from OSC input.

SelectX picks the key of the X component; the keys of Y and Z are derived from it. A warning is shown if no matching keys are found.

See also: [SelectVec2FromDict], [SelectFloatFromDict]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **DictionaryInput** (Dict`1 Required) | — |
| **SelectX** (String) | Key of the X component. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Numerics.Vector3 |

