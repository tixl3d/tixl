# CustomSDF

*in [Lib.field.generate.sdf](README.md)*

Creates an SDF from a short HLSL code fragment.

DistanceFunction is the body of a function: `p` is the sample position (float3), and the code must return the signed distance to the surface. Offset, A, B and C are available as parameters, and a GLSL-style mod() is predefined. The default code generates a sphere; the presets contain many fractal examples.

Render the result with [RaymarchField] and inspect it with [VisualizeFieldDistance]. Modify it with [TransformField], [BendField], [RepeatPolar] and other field operators.

See also: [FractalSDF], [BoxSDF]

Full documentation: https://help.tixl.app/advanced/UsingCustomShaders/

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Offset** (Vector3) | Generic float3 parameter available as Offset in the code. |
| **A** (Single) | Generic parameter available as A in the code. |
| **B** (Single) | Generic parameter available as B in the code. |
| **C** (Single) | Generic parameter available as C in the code. |
| **DistanceFunction** (String) | HLSL function body that returns the distance for position p. |
| **AdditionalDefines** (String) | Optional HLSL code inserted before the function, e.g. for helper functions or #defines. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

