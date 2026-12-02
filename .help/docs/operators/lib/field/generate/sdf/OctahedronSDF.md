# OctahedronSDF

*in [Lib.field.generate.sdf](README.md)*

Generates an octahedron as an SDF.

Render the result with [RaymarchField] and inspect it with [VisualizeFieldDistance]. Modify it with [TransformField], [BendField], [RepeatPolar] and other field operators.

See also: [BoxSDF], [PyramidSDF], [CombineSDF]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Center** (Vector3) | — |
| **Size** (Single) | Distance from the center to each tip. |
| **EdgeRadius** (Single) | Rounds the edges. This also grows the shape. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

