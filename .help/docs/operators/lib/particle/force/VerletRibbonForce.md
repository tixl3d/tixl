# VerletRibbonForce

*in [Lib.particle.force](README.md)*

Experimental. Simulates particles as chains of connected segments, like ropes or ribbons, using Verlet integration.

The chains are defined by the ReferencePoints: consecutive points form a chain and separators split chains. The first point of each chain is pinned. The particle count should match the reference point count, e.g. by emitting the reference points once.

AKA: rope, cloth, chain, hair

See also: [ParticleSystem]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Strength** (Single) | Blends the particle positions towards the constrained positions (0..1). |
| **SegmentLength** (Single) | Target distance between neighboring points of a chain. |
| **Direction** (Vector3) | Gravity direction and strength. |
| **ReferencePoints** (BufferWithViews Required) | Point lines that define the chains and their rest positions. |
| **ConstrainPasses** (Int32) | Number of constraint iterations per frame. More passes keep the segment lengths more stable. |
| **RestoreFactor** (Single) | Pulls the particles back towards the reference positions (0..1). |
| **Damping** (Single) | Fraction of the velocity kept per step. 1 keeps all momentum, lower values damp the motion. |

## Outputs
| Name | Type |
|---|---|
| **Particles** | T3.Core.DataTypes.ParticleSystem |

