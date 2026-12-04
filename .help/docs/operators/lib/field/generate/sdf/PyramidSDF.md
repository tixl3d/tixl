# PyramidSDF

*in [Lib.field.generate.sdf](README.md)*

Generates a four-sided pyramid as an SDF.

Render the result with [RaymarchField] and inspect it with [VisualizeFieldDistance]. Modify it with [TransformField], [BendField], [RepeatPolar] and other field operators.

See also: [OctahedronSDF], [BoxSDF], [CombineSDF]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Center** (Vector3) | — |
| **Scale** (Vector3) | Half width (X), half height (Y) and half depth (Z). The base is half the height below Center. |
| **UniformScale** (Single) | Multiplies Scale. |
| **Rounding** (Single) | Rounds the edges. This also grows the shape. |
| **Axis** (Int32) | Axis pointing to the tip. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

