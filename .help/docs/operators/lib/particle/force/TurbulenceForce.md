# TurbulenceForce

*in [Lib.particle.force](README.md)*

Adds a curl noise turbulence to the particle velocities.

Curl noise creates swirling, flow-like motion without sinks. An optional field can scale the effect per position.

AKA: noise, curl, swirl, wind

See also: [DirectionalForce], [VectorFieldForce], [SimNoiseOffset], [AddNoise]

Also check out the [HowToUseParticles] tutorial.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Amount** (Single) | Strength of the turbulence. |
| **Frequency** (Single) | Scale of the noise pattern. Higher values create smaller swirls. |
| **Phase** (Single) | Moves through the noise; can be animated, e.g. with [Time]. |
| **Variation** (Single) | Random noise offset per particle, which makes particles move less uniformly. |
| **ValueField** (ShaderGraphNode) | Optional field whose brightness scales the effect at each particle position. |
| **VariationGroupCount** (Int32) | Number of groups that share the same variation offset. 0 gives each particle its own offset. |

## Outputs
| Name | Type |
|---|---|
| **Particles** | T3.Core.DataTypes.ParticleSystem |

