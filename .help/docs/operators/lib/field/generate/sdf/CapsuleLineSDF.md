# CapsuleLineSDF

*in [Lib.field.generate.sdf](README.md)*

Generates a capsule connecting two points as an SDF.

Render the result with [RaymarchField] and inspect it with [VisualizeFieldDistance]. Modify it with [TransformField], [BendField], [RepeatPolar] and other field operators.

See also: [CylinderSDF], [ChainLinkSDF]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Center** (Vector3) | Offsets both points. |
| **StartingPoint** (Vector3) | Start of the capsule, relative to Center. |
| **EndPoint** (Vector3) | End of the capsule, relative to Center. |
| **Thickness** (Single) | Radius of the capsule. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

