# ReconstructiveForce

*in [Lib.particle.force](README.md)*

Pulls particles back towards their matching target points inside a spherical volume.

Each particle is blended towards the target point with the same index (wrapping around the target count), including its rotation and color, while its velocity is damped. The effect only applies within the volume defined by VolumeCenter, VolumeScale, VolumeStretch and VolumeRotate. Results are predictable only if the number of target points matches the number of particles, e.g. when using the emit points as targets.

AKA: reform, restore, attract

See also: [ParticleSystem]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **TargetPoints** (BufferWithViews Required) | Points the particles return to, usually the emit points. |
| **Strength** (Single) | How strongly particles are pulled to their targets per frame (0..1). |
| **DistanceMode** (Int32) | Which position decides whether a particle is inside the volume.<br/><br/>UsePointsPosition: the current particle position.<br/>UseTargetsPosition: the position of its target point. |
| **VolumeCenter** (Vector3) | — |
| **VolumeStretch** (Vector3) | — |
| **VolumeScale** (Single) | — |
| **VolumeRotate** (Vector3) | — |
| **FallOff** (Single) | Softness of the volume border. |
| **Bias** (Single) | Currently has no effect. |
| **GizmoVisibility** (GizmoVisibility) | Visibility of the volume gizmo. |

## Outputs
| Name | Type |
|---|---|
| **ParticleSystem** | T3.Core.DataTypes.ParticleSystem |

