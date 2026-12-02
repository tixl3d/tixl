# PerlinNoise

*in [Lib.numbers.float.random](README.md)*

Generates a continuously and randomly changing value in the predefined range based on Perlin Noise / Gradient Noise.

Useful to create random looking animations e.g. flickering light, wind, fire, camera shake, changing colors etc. Without OverrideTime the noise follows the playback time.

This creates PerlinNoise in 1 dimension. See [PerlinNoise2] and [PerlinNoise3] for operators with more dimensions.

AKA: noise, wiggle, jitter, shake

Also check out the [HowToAnimate] tutorial.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **OverrideTime** (Single Relevant) | If connected, this value is used instead of the playback time. |
| **Phase** (Single) | Offset added to the time. |
| **Frequency** (Single) | Defines the frequency. A high frequency generates more variation per time unit. |
| **Octaves** (Int32) | Number of noise layers with increasing detail, 1 to 20. |
| **Amplitude** (Single) | Multiplier for the output range, scaled from RangeMin. |
| **RangeMin** (Single) | Defines the lowest value of the noise. |
| **RangeMax** (Single) | Defines the highest value of the noise. |
| **GainAndBias** (Vector2) | X: gain, Y: bias. Weights the output towards certain ranges. 0.5, 0.5 keeps the distribution unchanged. |
| **Seed** (Int32) | Defines the seed for the randomness. Two exactly identical copies of the operator with different seeds always create different results. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Single |

