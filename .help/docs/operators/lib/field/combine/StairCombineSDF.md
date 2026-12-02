# StairCombineSDF

*in [Lib.field.combine](README.md)*

Combines two or more SDFs so that the seams become stairs, columns, grooves or tongues.

When bypassed, only the first connected SDF is passed through.

See also: [CombineSDF]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputFields** (ShaderGraphNode Required) | — |
| **K** (Single) | Size of the stair or column region in world units. For Groove and Tongue it is the depth. |
| **Steps** (Single) | Number of steps or columns. For Groove and Tongue it is the width. |
| **CombineMethod** (Int32) | Union, Difference and Intersection with columns or stairs. Groove cuts a carpenter-style groove into the first field where the following fields cross it, Tongue adds a ridge. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

