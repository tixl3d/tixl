# Random

*in [Lib.numbers.float.random](README.md)*

Generates a static pseudo-random value between Min and Max based on a seed.

See also: [FloatHash], [PerlinNoise]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Seed** (Int32) | Different seeds produce different values. |
| **Min** (Single) | Lower limit for the random value |
| **Max** (Single) | Upper limit for the random value |
| **UniqueForChild** (Boolean) | Adds a value derived from the operator instance to the seed, so copies of the operator with the same seed produce different values. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Single |

