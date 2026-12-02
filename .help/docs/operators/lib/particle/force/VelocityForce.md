# VelocityForce

*in [Lib.particle.force](README.md)*

Accelerates, damps or limits the speed of particles without changing their direction.

Useful for pumping or beat-synced speed effects. Particles without velocity are not affected.

AKA: speed, damping, limit

See also: [DirectionalForce], [ParticleSystem]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Amount** (Single) | Overall strength of the acceleration. |
| **Accelerate** (Single) | Change of speed per frame. Negative values slow particles down. |
| **Variation** (Single) | Random reduction of the strength per particle (0..1). |
| **VariationGainAndBias** (Vector2) | Shapes the random distribution of the variation. |
| **MinSpeed** (Single) | Lower speed limit. Always applied. |
| **MaxSpeed** (Single) | Upper speed limit. Always applied. |

## Outputs
| Name | Type |
|---|---|
| **Particles** | T3.Core.DataTypes.ParticleSystem |

