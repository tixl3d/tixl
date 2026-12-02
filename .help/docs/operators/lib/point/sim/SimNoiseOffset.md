# SimNoiseOffset

*in [Lib.point.sim](README.md)*

Adds Perlin or curl noise movement to a simulation buffer.

Different from [AddNoise], this effect modifies the original buffer in place, so the movement accumulates over time. Use it with [PointSimulation].

See also: [TurbulenceForce]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **GPoints** (BufferWithViews Required) | — |
| **Amount** (Single) | Strength of the movement per frame. |
| **Frequency** (Single) | Spatial frequency of the noise. Higher values create smaller swirls. |
| **Phase** (Single) | Defines the phase of the noise and can be animated with a [Value], e.g. using [Time]. |
| **Variation** (Single) | Randomly offsets the noise lookup per point, so neighboring points move less uniformly. |
| **AmountDistribution** (Vector3) | Multiplier for the individual axes to amplify / attenuate the noise in certain directions. |
| **RotLookupDistance** (Single) | Defines the rotation lookup distance |
| **UseCurlNoise** (Boolean) | Uses divergence-free curl noise instead of simplex noise, which creates swirling, fluid-like movement. |
| **IsEnabled** (Boolean) | Toggles the effect on / off |

## Outputs
| Name | Type |
|---|---|
| **OutBuffer** | T3.Core.DataTypes.BufferWithViews |

