# ShiftCamera

*in [Lib.render.camera](README.md)*

Shifts the clip space of the current context projection matrix for the connected subgraph.

This works like an additional lens shift on top of the current camera and might be useful for the implementation of obscure rendering tricks.

See also: [Camera]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Command** (Command Required) | — |
| **Translation** (Vector3) | X and Y shift the projection (lens shift). Z is divided by 1000 and offsets the clip space depth. |
| **Scale** (Vector3) | Currently not used. |
| **UniformScale** (Single) | Currently not used. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

