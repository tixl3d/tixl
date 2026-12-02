# AnimInt

*in [Lib.numbers.anim.animators](README.md)*

Generates a beat-synced integer that counts up in steps.

The result is the integer part of time × Rate + Phase. With Rate 1 it increments once per bar.

See also: [AnimBoolean], [AnimValue], [Counter]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Modulo** (Int32) | If not 0, the result wraps around to 0 … Modulo-1. |
| **OverrideTime** (Single) | If connected, used instead of the current time. |
| **Rate** (Single) | — |
| **Phase** (Single) | — |
| **AllowSpeedFactor** (Int32) | — |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Int32 |
| **WasHit** | System.Boolean |

