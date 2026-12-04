# SpreadLayout

*in [Lib.render.transform](README.md)*

Distributes the connected draw commands along a line and applies a common transform and color to them.

Each connected command is moved by an equal fraction of Spread, in the order of the connections.

AKA: layout, arrange, distribute, row, stack

See also: [SpreadIntoGrid], [Group]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Commands** (Command Required) | Draw commands to distribute. |
| **Spread** (Vector3) | Distance between the first and the last command. |
| **Translation** (Vector3) | — |
| **Rotation** (Vector3) | — |
| **Scale** (Vector3) | — |
| **UniformScale** (Single) | — |
| **Pivot** (Single) | Alignment of the distribution relative to Translation. 0.5 centers it, 1 places the first command and 0 the last command at Translation. |
| **IsEnabled** (Boolean) | If disabled, nothing is drawn. |
| **Color** (Vector4) | Multiplied with the color of the connected operators. |
| **ForceColorUpdate** (Boolean) | Invalidates the connected subgraph every frame, so that animated colors are applied by operators that would otherwise cache their result. This can be expensive. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

