# AnimBoolean

*in [Lib.numbers.anim.animators](README.md)*

Outputs true for one frame each time the beat-synced counter advances to the next whole step.

The counter is computed as time × Rate + Phase. With Rate 1 it fires once per bar, with Rate 4 once per beat.

AKA: metronome, tick, clock, pulse

See also: [AnimInt], [AnimValue], [Trigger]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Rate** (Single) | Steps per bar. |
| **Phase** (Single) | Offset in steps. |
| **AllowSpeedFactor** (Int32) | — |

## Outputs
| Name | Type |
|---|---|
| **TriggerOutput** | System.Boolean |

