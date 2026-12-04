# Group

*in [Lib.render.transform](README.md)*

Groups several draw commands and applies a transform and color to all of them.

Similar to [Execute], but it also allows to transform the subgraph like [Transform] and multiplies the color of all draw operators within it. If the alpha of Color is 0, the group is not drawn at all.

AKA: null, parent, layer, folder, container

See also: [Execute], [Transform], [SpreadLayout]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Commands** (Command Required) | — |
| **Translation** (Vector3) | Moves the subgraph. |
| **Rotation** (Vector3) | Rotation in degrees around the x-axis (horizontal), y-axis (vertical) and z-axis (forward). |
| **Scale** (Vector3) | Scales the subgraph along the individual axes. |
| **UniformScale** (Single) | Uniformly scales the subgraph. |
| **IsEnabled** (Boolean) | If disabled, the connected commands are not drawn. |
| **Color** (Vector4) | Multiplied with the color of all operators in the group. An alpha of 0 skips drawing the group. |
| **ForceColorUpdate** (Boolean) | Invalidates the connected subgraph every frame, so that animated colors are applied by operators that would otherwise cache their result. This can be expensive. |
| **EnableProfiling** (Boolean) | Measures the time it takes to update the content of this group.<br/>The measurements are shown in the IO window. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

