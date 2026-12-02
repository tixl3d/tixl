# DirectionalForce

*in [Lib.particle.force](README.md)*

Accelerates all particles in a constant direction.

Useful for simulating gravity, wind or other constant forces.

AKA: gravity, wind

See also: [TurbulenceForce], [VelocityForce]

Also check out the [HowToUseParticles] tutorial.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Amount** (Single) | Strength of the force. |
| **Direction** (Vector3) | Direction of the acceleration. Its length also scales the force.<br/><br/>Tip: Enable ShowGizmo to see the direction as arrows. |
| **RandomAmount** (Single) | Random additional strength per particle (0 to RandomAmount times Amount). |
| **ShowGizmo** (GizmoVisibility) | Shows the direction as arrows in the output view. |

## Outputs
| Name | Type |
|---|---|
| **Particles** | T3.Core.DataTypes.ParticleSystem |

