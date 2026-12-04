# MeshVolumeForce

*in [Lib.particle.force](README.md)*

Uses a mesh as a volume that particles collide with, are attracted to or repelled from.

Experimental. It works like [FieldVolumeForce] but uses the closest face of a mesh instead of a distance field. Each particle checks all faces of the mesh, so it is only suitable for low-poly meshes.

AKA: collider, container

See also: [FieldVolumeForce], [FollowMeshSurfaceForce]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Mesh** (MeshBuffers Required) | Low-poly mesh used as the volume. |
| **Amount** (Single) | Overall strength of the force and of the bounce. |
| **Attraction** (Single) | Acceleration towards the surface for particles outside the volume. |
| **AttractionDecay** (Single) | How quickly the attraction decreases with the distance from the surface. |
| **Repulsion** (Single) | Acceleration outwards for particles inside the volume. |
| **Bounciness** (Single) | Velocity factor applied on collision. |
| **RandomizeBounce** (Single) | Random variation of the bounciness per particle. |
| **ReflectOnCollision** (Boolean) | Reflects the particle velocity at the surface when a particle crosses it. |
| **RandomizeReflection** (Single) | Random variation of the reflection direction. |
| **InvertVolume** (Boolean) | Swaps inside and outside, e.g. to contain particles inside the mesh. |
| **ApplyColorOnCollision** (Boolean) | Currently has no effect. |
| **ExecuteEveryNthFrame** (Int32) | Updates each group of particles only every Nth frame to reduce the cost. |

## Outputs
| Name | Type |
|---|---|
| **Particles** | T3.Core.DataTypes.ParticleSystem |

