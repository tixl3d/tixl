# BoxSDF

*in [Lib.field.generate.sdf](README.md)*

Generates a box with optionally rounded edges as an SDF.

Render the result with [RaymarchField] and inspect it with [VisualizeFieldDistance]. Modify it with [TransformField], [BendField], [RepeatPolar] and other field operators.

AKA: cube

See also: [CylinderSDF], [BoxFrameSDF], [OctahedronSDF], [CubeMesh]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Center** (Vector3) | — |
| **Size** (Vector3) | Width, height and depth of the box. |
| **UniformScale** (Single) | Multiplies Size. |
| **EdgeRadius** (Single) | Radius of the rounded edges. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

