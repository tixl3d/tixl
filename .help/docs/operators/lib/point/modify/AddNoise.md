# AddNoise

*in [Lib.point.modify](README.md)*

Offsets point positions with 3D simplex noise and rotates the points to follow the distorted space.

The noise is sampled at each point position, so neighboring points move coherently. Animate Phase to make the noise flow.

AKA: noise, turbulence, jitter, displace

See also: [SimNoiseOffset], [TurbulenceForce], [RandomizePoints]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Points** (BufferWithViews Required) | — |
| **Strength** (Single) | Overall noise amplitude. Internally divided by 10. |
| **StrengthFactor** (Int32) | Optionally scales the strength per point with its F1 or F2 attribute. |
| **Frequency** (Single) | Defines the frequency, i.e., how fast the points move. |
| **Phase** (Single) | Defines the phase of the noise and can be animated with a [Value], e.g., using [Time]. |
| **Variation** (Single) | Adds a random per-point offset to the noise lookup, so that neighboring points move less coherently. |
| **AmountDistribution** (Vector3) | Multiplier for the individual axes to amplify/attenuate the noise in certain directions. |
| **RotationLookupDistance** (Single) | Distance of the neighbor samples used to derive the new orientation from the distorted noise space.<br/><br/>Values of 0 produce invalid rotations. |
| **NoiseOffset** (Vector3) | Shifts the noise per axis. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.BufferWithViews |

