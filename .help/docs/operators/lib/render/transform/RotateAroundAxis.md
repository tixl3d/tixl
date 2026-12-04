# RotateAroundAxis

*in [Lib.render.transform](README.md)*

Rotates the connected subgraph around an arbitrary axis through the origin.

See also: [Transform], [RotateTowards]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Command** (Command Required) | — |
| **Angle** (Single Relevant) | Rotation angle in degrees. |
| **Axis** (Vector3) | Direction of the rotation axis. Should be normalized (length of 1), otherwise the result gets distorted. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

