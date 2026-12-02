# BlendSDFWithSDF

*in [Lib.field.combine](README.md)*

Switches between two SDFs depending on a third field used as mask.

Where the WeightField distance (minus Offset) is negative FieldA is used, where it is positive FieldB. Range controls the width of the smooth transition. Colors are blended accordingly. All three inputs must be connected.

See also: [CombineSDF]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **FieldA** (ShaderGraphNode Required) | — |
| **FieldB** (ShaderGraphNode Required) | — |
| **WeightField** (ShaderGraphNode Required) | Field used as mask. Its distance decides which field is used. |
| **Range** (Single) | Width of the transition in world units. 0 gives a hard switch. |
| **Offset** (Single) | Shifts the switching border by offsetting the mask distance. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

