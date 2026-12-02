# Time

*in [Lib.numbers.anim.time](README.md)*

Returns the current time in bars or seconds.

In most situations this is the playback time. It can be overridden by ops like [SetTime] or [TimeClip]. At 120 BPM one bar equals 2 seconds.

AKA: clock, seconds, bars

See also: [ConvertTime], [AnimValue], [StopWatch]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **SpeedFactor** (Single) | Multiplies the time. |
| **Mode** (Int32) | - LocalIdleMotionFxTime: Context time including idle motion (keeps running while playback is paused).<br/>- LocalTime: Context time without idle motion.<br/>- PlaybackTime: Global playback time, ignores local time overrides.<br/>- Runtime: Time since application start.<br/>- Frozen: Always 0. |
| **Units** (Int32) | — |

## Outputs
| Name | Type |
|---|---|
| **Timefloat** | System.Single |

