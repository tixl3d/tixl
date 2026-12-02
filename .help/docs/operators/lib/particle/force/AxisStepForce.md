# AxisStepForce

*in [Lib.particle.force](README.md)*

Kicks randomly selected particles along a random X, Y or Z axis direction.

Whenever ApplyTrigger is active, a random ratio of the particles is selected and gets a new velocity along one of the axes. This creates stepped, technical looking motion paths.

Tips:
- Increase the Drag of the [ParticleSystem] so the particles stop between the steps.
- With AxisSpace set to RotationSpace, the axes follow the particle orientation, which depends on OrientTowardsVelocity of the [ParticleSystem].

See also: [SnapToAnglesForce], [VelocityForce]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **ApplyTrigger** (Boolean) | Applies the step while true. Connect a trigger, e.g. synced to the beat. |
| **Strength** (Single) | Velocity of the step. |
| **RandomizeStrength** (Single) | Random variation of the strength per particle. |
| **SelectRatio** (Single) | Ratio of particles (0..1) that are affected by each step. |
| **AxisDistribution** (Vector3) | Relative probability of the X, Y and Z axes being chosen. |
| **AddOriginalVelocity** (Single) | How much of the previous velocity is kept. 0 replaces it, 1 adds the step to it. |
| **StrengthDistribution** (Vector3) | Scales the strength per axis. |
| **AxisSpace** (Int32) | ObjectSpace: uses the world axes.<br/>RotationSpace: uses the axes of each particle's orientation. |
| **Seed** (Int32) | Random seed for the particle selection. If 0, the current frame is used, so a new selection is made every step. |

## Outputs
| Name | Type |
|---|---|
| **Particles** | T3.Core.DataTypes.ParticleSystem |

