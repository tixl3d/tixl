# AmplifyValues

*in [Lib.numbers.floats.process](README.md)*

Smooths or amplifies each value of a float list over time. This can be used to extract beats in an audio spectrum.

For each entry a running average is kept. The output mixes the current value, the average, and the part of the value that is above the average. The values are only updated when the incoming list changes.

See also: [DampFloatList], [DampPeakDecay]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Smoothing** (Single) | Damping of the running average, between 0 and 1. Higher values react more slowly. |
| **MixAverage** (Single) | Amount of the running average in the output. |
| **MixCurrent** (Single) | Amount of the current value in the output. |
| **MixAboveAverage** (Single) | Amount of the difference above the running average in the output. Useful to emphasize sudden rises. |
| **Input** (List`1) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | System.Collections.Generic.List`1[System.Single] |

