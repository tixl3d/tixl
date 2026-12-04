# VectorFieldForce

*in [Lib.particle.force](README.md)*

Accelerates particles by the vectors of a vector field sampled at their positions.

The XYZ components of the field are added to the velocity, scaled by Amount and by the field's W component. This constantly adds energy to the system, so the Drag of the [ParticleSystem] might need to be increased.

AKA: flow, vector field

See also: [TurbulenceForce], [TextureMapForce]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **VectorField** (ShaderGraphNode Required) | Field whose XYZ values define the acceleration. |
| **Amount** (Single) | Strength of the force. |
| **Randomize** (Single) | Random additional strength per particle (0 to Randomize times Amount). |

## Outputs
| Name | Type |
|---|---|
| **Particles** | T3.Core.DataTypes.ParticleSystem |

