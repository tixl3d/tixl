# ComposeVec3FromList

*in [Lib.numbers.floats.conversion](README.md)*

Composes a Vector3 by selecting floats from a list.

This can be useful for converting data from OSC messages into positions or rotations. Each picked value is remapped from InputRange to OutputRange and can optionally be smoothed with a spring.

See also: [PickFloatFromList]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Input** (List`1) | — |
| **IndexForX** (Int32) | List index for the X component. Indices outside the list result in NaN. |
| **IndexForY** (Int32) | — |
| **IndexForZ** (Int32) | — |
| **InputRange** (Vector2) | X: input value that maps to OutputRange.X. Y: input value that maps to OutputRange.Y. |
| **OutputRange** (Vector2) | Target range for the remapped values. |
| **SpringDamping** (Single) | Smooths the values with a spring. 0 disables smoothing. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Numerics.Vector3 |

