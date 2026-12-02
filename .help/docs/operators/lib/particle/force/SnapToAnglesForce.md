# SnapToAnglesForce

*in [Lib.particle.force](README.md)*

Gradually aligns the particle velocities to fixed angle steps within a plane.

This creates angular, circuit-like motion paths. The plane can be the camera view or one of the world planes. The velocity component perpendicular to the plane is kept unless KeepPlanar is increased.

Tips:
- Combine with [TurbulenceForce] and draw with [PointTrail] and [DrawLines].
- It has no effect on particles without velocity or with velocity only perpendicular to the plane.

See also: [AxisStepForce]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Amount** (Single) | How strongly the direction is snapped to the nearest step (0..1). |
| **AngleCount** (Single) | Size of the angle steps in degrees, e.g. 90 for four directions or 45 for eight. |
| **VariationThreshold** (Single) | How frequently random rotations occur: 0 never. 1 always. |
| **Variation** (Single) | If a random threshold is exceeded, define the amount of random rotation the particle will do. |
| **KeepPlanar** (Single) | Removes the velocity component perpendicular to the plane (0..1). Useful to emphasize the angled directions. |
| **Twist** (Single) | Rotates the snapped directions. Might lead to unpredictable but interesting effects. |
| **Mode** (Int32) | Plane in which the angles are snapped.<br/><br/>CameraSpace: the view plane of the camera.<br/>WorldSpaceXY, WorldSpaceXZ, WorldSpaceYZ: the corresponding world plane. |

## Outputs
| Name | Type |
|---|---|
| **Particles** | T3.Core.DataTypes.ParticleSystem |

