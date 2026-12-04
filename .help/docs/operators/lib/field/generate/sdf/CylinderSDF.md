# CylinderSDF

*in [Lib.field.generate.sdf](README.md)*

Generates a cylinder with optionally rounded edges as an SDF.

Render the result with [RaymarchField] and inspect it with [VisualizeFieldDistance]. Modify it with [TransformField], [BendField], [RepeatPolar] and other field operators.

See also: [PrismSDF], [CapsuleLineSDF], [CylinderMesh]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Center** (Vector3) | — |
| **Radius** (Single) | Radius of the cylinder. |
| **Height** (Single) | Total height of the cylinder. |
| **Rounding** (Single) | Radius of the rounded edges. |
| **Axis** (Int32) | Axis along which the cylinder is aligned. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

