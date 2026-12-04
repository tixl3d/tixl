# SumRange

*in [Lib.numbers.floats.process](README.md)*

Sums up the values of a float list between two indices.

The upper limit is exclusive. This can be useful for beat detection on an FFT analysis.

See also: [AudioFrequencies], [DetectBpm], [DampPeakDecay]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **LowerLimit** (Int32) | Index of the first summed entry. |
| **UpperLimit** (Int32) | Index after the last summed entry. Clamped to the list length. |
| **Input** (List`1) | — |

## Outputs
| Name | Type |
|---|---|
| **Selected** | System.Single |

