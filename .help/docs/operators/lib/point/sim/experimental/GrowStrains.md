# GrowStrains

*in [Lib.point.sim.experimental](README.md)*

Animates F1 weights along line strains, driven by the age of their spawn points.

A look-up texture defines the growth progression:

- Age from left (birth) to right (death)
- Strain length from bottom (root, spawn position) to top
- R: Width
- G: Noise amount
- B: Twist

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **GPoints** (BufferWithViews) | — |
| **GTargets** (BufferWithViews) | — |
| **Variation** (Single) | — |
| **NoiseAmount** (Single) | — |
| **Frequency** (Single) | — |
| **NoisePhase** (Single) | — |
| **NoiseDistribution** (Vector3) | — |
| **NoiseRotationLookUp** (Single) | — |
| **Length** (Single) | — |
| **Width** (Single) | — |
| **NoiseDensity** (Single) | — |

## Outputs
| Name | Type |
|---|---|
| **OutBuffer** | T3.Core.DataTypes.BufferWithViews |

