# DetectPulse

*in [Lib.numbers.float.process](README.md)*

Detects if rapid changes within an input signal exceed a threshold. This can be useful for detecting beats in OSC or audio signals.

The value is compared to a damped copy of itself. A pulse is reported for a single frame when the value drops below the damped value by more than Threshold.

See also: [HasValueChanged], [PeakLevel]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Value** (Single) | — |
| **Threshold** (Single) | Minimum difference between damped and current value that triggers a pulse. |
| **Damping** (Single) | Damping of the reference value, between 0 and 1. Higher values react more slowly. |
| **MinTimeBetweenHits** (Single) | Minimum time in bars between two pulses. |

## Outputs
| Name | Type |
|---|---|
| **HasChanged** | System.Boolean |
| **DebugValue** | System.Single |

