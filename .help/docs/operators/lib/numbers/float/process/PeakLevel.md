# PeakLevel

*in [Lib.numbers.float.process](README.md)*

Analyzes the incoming value changes and outputs information about peaks.

Outputs:
- AttackLevel: change of the value since the last frame.
- FoundPeak: true for a frame when the value rose by more than Threshold.
- TimeSincePeak: seconds since the last peak.
- MovingSum: running sum of all changes, roughly following the input value.

See also: [DetectPulse], [HasValueChanged]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Value** (Single) | — |
| **Threshold** (Single) | Minimum increase within one frame to count as a peak, e.g. to filter out noise. |
| **MinTimeBetweenPeaks** (Single) | Minimum time in seconds before another peak can be registered. |

## Outputs
| Name | Type |
|---|---|
| **AttackLevel** | System.Single |
| **FoundPeak** | System.Boolean |
| **TimeSincePeak** | System.Single |
| **MovingSum** | System.Single |

