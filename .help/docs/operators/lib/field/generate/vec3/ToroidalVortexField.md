# ToroidalVortexField

*in [Lib.field.generate.vec3](README.md)*

Generates a vector field that swirls around a ring, like a smoke ring.

The XYZ channels of the field hold the vectors, the W channel the falloff weight. Use it with [ApplyVectorField] to orient points.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Center** (Vector3) | — |
| **Radius** (Single) | Radius of the ring that the field swirls around. |
| **Range** (Single) | Distance from the ring at which the field fades to zero. |
| **SwirlGain** (Single) | Strength of the rotation around the ring. |
| **RadialGain** (Single) | Strength of the pull towards the ring. Negative values push away. |
| **FallOffRate** (Single) | Exponent of the falloff within Range. Higher values keep the field strong longer before it fades. |
| **Axis** (Int32) | Axis around which the ring is oriented. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

