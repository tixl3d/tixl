# FractalSDF

*in [Lib.field.generate.sdf](README.md)*

Generates a Mandelbox fractal as an SDF.

For more fractals check the presets of [CustomSDF].

Render the result with [RaymarchField] and inspect it with [VisualizeFieldDistance]. Modify it with [TransformField], [BendField], [RepeatPolar] and other field operators.

See also: [CustomSDF]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Scale** (Single) | Scale factor of each iteration. Defines the overall shape and detail of the fractal. |
| **Minrad** (Single) | Minimum radius of the sphere fold, clamped to 0..1. |
| **Clamping** (Vector3) | Box fold: X and Y are the clamp range, Z is the fold factor. X and Y only have an effect with Z > 0. |
| **Increment** (Vector3) | Offset added in each iteration. |
| **Fold** (Vector2) | Lower and upper limit of the sphere fold scaling. |
| **Iterations** (Int32) | Number of fractal iterations, clamped to 1..20. More iterations add detail but cost performance; values above 10 may be too slow at 1080p. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

