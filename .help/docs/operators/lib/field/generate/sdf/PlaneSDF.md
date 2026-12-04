# PlaneSDF

*in [Lib.field.generate.sdf](README.md)*

Generates an infinite flat plane as an SDF.

Everything below the plane (opposite to its normal) is inside. Render the result with [RaymarchField] and inspect it with [VisualizeFieldDistance]. Modify it with [TransformField], [BendField], [RepeatPolar] and other field operators.

See also: [RotatedPlaneSDF], [QuadMesh]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Center** (Vector3) | Position on the plane. |
| **Axis** (Int32) | Direction of the plane normal. The Neg variants flip the inside and outside. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

