# PrismSDF

*in [Lib.field.generate.sdf](README.md)*

Generates a 3- or 6-sided prism as an SDF.

The triangular prism does not support rounded edges. Render the result with [RaymarchField] and inspect it with [VisualizeFieldDistance]. Modify it with [TransformField], [BendField], [RepeatPolar] and other field operators.

See also: [CylinderSDF]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Center** (Vector3) | — |
| **Radius** (Single) | Size of the cross section. |
| **Length** (Single) | Total length of the prism. |
| **EdgeRadius** (Single) | Radius of the rounded edges. Only used with 6 sides. |
| **Sides** (Int32) | Number of sides: 3 or 6. |
| **Axis** (Int32) | Axis along which the prism is aligned. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

