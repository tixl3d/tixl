# GetFrameSpeedFactor

*in [Lib.numbers.anim.time](README.md)*

Returns the factor between the actual frame rate and 60 fps.

For example it is 2 on 120 Hz displays and 25/60 when rendering a 25 fps image sequence. Simulation operators like [ParticleSystem] should apply this factor to their speed.

## Outputs
| Name | Type |
|---|---|
| **FrameSpeedFactor** | System.Single |

