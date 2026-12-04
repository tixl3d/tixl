# BoxFrameSDF

*in [Lib.field.generate.sdf](README.md)*

Generates the edges of a box as an SDF.

Render the result with [RaymarchField] and inspect it with [VisualizeFieldDistance]. Modify it with [TransformField], [BendField], [RepeatPolar] and other field operators. Use [RepeatFieldLimit] to build chains or lattices.

See also: [BoxSDF], [OctahedronSDF], [PyramidSDF]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Center** (Vector3) | — |
| **Size** (Vector3) | Width, height and depth of the box. |
| **UniformScale** (Single) | Multiplies Size. |
| **Thickness** (Single) | Thickness of the frame bars. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

