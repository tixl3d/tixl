# FieldVolumeForce

*in [Lib.particle.force](README.md)*

Uses a signed distance field as a volume that particles collide with, are attracted to or repelled from.

Particles crossing the surface bounce off it. Particles outside are attracted towards the surface, particles inside are pushed out. With InvertVolume the inside and outside are swapped, e.g. to keep particles within a volume. Needs an SDF like [SphereSDF] or [CylinderSDF].

AKA: collider, container

See also: [FieldDistanceForce], [MeshVolumeForce]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Field** (ShaderGraphNode Required) | Signed distance field, e.g. from [SphereSDF] or [BoxSDF]. |
| **Amount** (Single) | Overall strength of the force and of the bounce. |
| **Attraction** (Single) | Acceleration towards the surface for particles outside the volume. |
| **AttractionDecay** (Single) | How quickly the attraction decreases with the distance from the surface. |
| **Repulsion** (Single) | Acceleration outwards for particles inside the volume. |
| **ReflectOnCollision** (Boolean) | Reflects the particle velocity at the surface when a particle crosses it. |
| **Bounciness** (Single) | Velocity factor applied on collision. |
| **RandomizeBounce** (Single) | Random variation of the bounciness per particle. |
| **RandomizeReflection** (Single) | Random variation of the reflection direction. |
| **InvertVolume** (Boolean) | Swaps inside and outside, e.g. to contain particles inside the volume. |
| **NormalSamplingDistance** (Single) | Offset used to sample the field gradient for the surface normal. Larger values give smoother normals. |
| **ApplyColorOnCollision** (Boolean) | Sets the particle color to the field color on collision. |

## Outputs
| Name | Type |
|---|---|
| **Particles** | T3.Core.DataTypes.ParticleSystem |

