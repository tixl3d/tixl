# CombineSDF

*in [Lib.field.combine](README.md)*

Combines two or more connected SDFs with the selected boolean or blend method.

The fields are combined in the order they are connected. Colors defined with [SetSDFMaterial] are blended along.

When bypassed, only the first connected SDF is passed through.

See also: [StairCombineSDF], [BlendSDFWithSDF]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputFields** (ShaderGraphNode Required) | — |
| **K** (Single) | Size of the blend, round, chamfer, pipe or engraving in world units. Also controls the width of the color blending. |
| **CombineMethod** (Int32) | Union, CutOut (subtracts the following fields) and Intersect have Round and Chamfer variants that bevel the seam with radius K. UnionSoft and UnionSmooth blend the shapes smoothly.<br/>Pipe only keeps a pipe of radius K along the intersection. Engrave cuts a v-shaped groove of size K where the fields meet. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

