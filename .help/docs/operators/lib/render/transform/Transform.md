# Transform

*in [Lib.render.transform](README.md)*

Moves, rotates and scales the connected subgraph.

Transform operators can be chained to build hierarchies and local pivots.

AKA: xform, move, translate, rotate, scale

See also: [Group], [RotateTowards], [RotateAroundAxis], [Shear]

Also check out the [HowToDrawThings] tutorial.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Command** (Command Required) | The subgraph to transform. |
| **Translation** (Vector3) | Moves the subgraph. |
| **Rotation** (Vector3) | Rotation in degrees around the x-axis (horizontal), y-axis (vertical) and z-axis (forward). |
| **Scale** (Vector3) | Scales the subgraph along the individual axes. |
| **UniformScale** (Single) | Uniformly scales the subgraph. |
| **Pivot** (Vector3) | Center point for rotation and scaling. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

