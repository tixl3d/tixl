# NoiseField

*in [Lib.geometry.field](README.md)*

A ScalarField of 3D gradient noise sampled at the field position.

Octaves are summed as fBm and normalized, so values stay roughly within -Amplitude..Amplitude, centered at zero. Use [RemapFieldValues] with a [GainAndBiasCurve] to shape the result.

AKA: perlin, fbm, turbulence

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Frequency** (Single) | Number of noise features per world unit. |
| **Octaves** (Int32) | Number of fBm octaves, clamped to 1..8. |
| **Amplitude** (Single) | Approximate maximum absolute value of the field. |
| **Offset** (Vector3) | Moves the noise in space. Animate it to make the noise flow. |
| **Seed** (Int32) | — |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ScalarField |

