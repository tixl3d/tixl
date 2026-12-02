# DelayBoolean

*in [Lib.numbers.bool.process](README.md)*

Delays a boolean signal by a number of frames.

The op only updates when time advances, so it holds its output while playback is paused. While the internal queue is still filling after a change of FrameCount, the output is false.

See also: [DelayTriggerChange]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Trigger** (Boolean Required) | — |
| **FrameCount** (Int32) | Delay in frames (0…500). 0 passes the input through. |

## Outputs
| Name | Type |
|---|---|
| **DelayedTrigger** | System.Boolean |

