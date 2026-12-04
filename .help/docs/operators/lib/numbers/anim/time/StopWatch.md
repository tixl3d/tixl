# StopWatch

*in [Lib.numbers.anim.time](README.md)*

Measures the time since the last reset.

The Delta output returns the time since ResetTrigger last became true. LastDuration returns the duration of the previous interval in seconds.

AKA: timer

See also: [Time], [RunTime]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **ResetTrigger** (Boolean) | — |
| **DurationIn** (Int32) | Unit of the Delta output. |
| **PauseWithPlayback** (Boolean) | If true, Delta only advances while playback is running. |

## Outputs
| Name | Type |
|---|---|
| **Delta** | System.Single |
| **LastDuration** | System.Single |

