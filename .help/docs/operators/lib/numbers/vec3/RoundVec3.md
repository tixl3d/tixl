# RoundVec3

*in [Lib.numbers.vec3](README.md)*

Rounds each component of a Vector3 to steps of 1 / Precision.

This can be useful for snapping positions onto a grid.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Value** (Vector3 Relevant) | — |
| **Precision** (Vector3) | Steps per unit for each axis, e.g. 2 snaps to 0.5. 0 results in invalid values. |
| **Mode** (Int32) | Round to nearest, Floor (down) or Ceiling (up). |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Numerics.Vector3 |

