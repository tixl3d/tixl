# SampleFieldPoints

*in [Lib.field.render](README.md)*

Samples a field at each point position and writes the distance into F1 or F2 of the points.

See also: [RaymarchPoints], [ApplyVectorField], [SelectPointsWithSDF]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Points** (BufferWithViews Required) | — |
| **Field** (ShaderGraphNode Required) | — |
| **WriteTo** (Int32) | 0: nothing, 1: F1, 2: F2. |

## Outputs
| Name | Type |
|---|---|
| **Result2** | T3.Core.DataTypes.BufferWithViews |

