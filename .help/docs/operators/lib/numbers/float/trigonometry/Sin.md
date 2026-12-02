# Sin

*in [Lib.numbers.float.trigonometry](README.md)*

Creates a sine wave.

Computes sin(Input / Period + Phase) * Amplitude + Offset.

AKA: sine, wave, oscillate, lfo

Tips:
- Connect [Time] to Input to get a continuous oscillation.

See also: [Cos], [AnimValue], [SampleCurve]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Input** (Single) | e.g. from [Time]. |
| **Period** (Single) | Divides the input. One full cycle takes 2π × Period input units. Must not be 0. |
| **Phase** (Single) | Offset of the wave in radians. |
| **Amplitude** (Single) | Scales the wave. The output ranges from Offset-Amplitude to Offset+Amplitude. |
| **Offset** (Single) | Added to the output. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Single |

