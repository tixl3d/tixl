# SdfToVector

*in [Lib.field.use](README.md)*

Converts an SDF to a vector field pointing away from the surface, by sampling the gradient of the distance.

The XYZ channels hold the normalized direction, W keeps the distance. Use it with [ApplyVectorField].

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputField** (ShaderGraphNode) | — |
| **LookUpDistance** (Single) | Sampling offset for the gradient. Larger values smooth the directions. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

