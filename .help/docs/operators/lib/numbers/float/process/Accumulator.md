# Accumulator

*in [Lib.numbers.float.process](README.md)*

Accumulates a value with the incoming increment.

In PerFrame mode the increment is added once per frame. In PerSeconds mode it is a rate: with an increment of 1 the value grows by 1 unit per second of playback.

AKA: integrate, counter

See also: [Time], [Counter] (counts in steps)

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Increment** (Single) | Amount added per frame or per second, depending on Accumulate. |
| **Accumulate** (Int32) | PerFrame: add the increment each frame.<br/>PerSeconds: multiply the increment with the frame duration in seconds. |
| **Running** (Boolean) | Pauses accumulation while disabled. |
| **StartValue** (Single) | Value the accumulator starts with and is reset to.<br/><br/>Changes are only applied after the reset trigger has been used. |
| **ResetTrigger** (Boolean) | Resets the accumulator to StartValue. |
| **Modulo** (Single) | Wraps the output to loop the value. Ignored when 0 or below. |
| **Range** (Vector2) | Limits the accumulated value to X (min) and Y (max). 0, 0 means unlimited. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Single |

