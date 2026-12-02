# CollisionForce

*in [Lib.particle.force](README.md)*

Simulates collisions between particles treated as spheres.

The radius of each particle is set on emission by the Scale of its emit point multiplied by the RadiusFactor of the [ParticleSystem]. Neighbors are found with a spatial hash grid, so only particles within about one CellSize are considered.

Tips:
- Increase the radius (via the emit point scale or RadiusFactor) and adjust the size of [DrawPoints] accordingly.
- Increase the Drag of the [ParticleSystem] to stabilize the simulation.

See also: [FieldVolumeForce]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **CellSize** (Single) | Size of the grid cells used to find neighboring particles. Should be at least twice the particle radius. |
| **Bounciness** (Single) | Velocity factor applied when particles bounce off each other. |
| **Attraction** (Single) | Attraction between particles that are not touching. Negative values repel. |
| **IsEnabled** (Boolean) | — |
| **AttractionDecay** (Single) | How quickly the attraction decreases with distance (exponent). |
| **CollisionResolve** (Single) | How strongly overlapping particles are pushed apart per frame (0..1). |

## Outputs
| Name | Type |
|---|---|
| **Particles** | T3.Core.DataTypes.ParticleSystem |

