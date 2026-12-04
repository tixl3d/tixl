# AnimValue

*in [Lib.numbers.anim.animators](README.md)*

Generates a repetitive LFO-like signal synced to the current BPM rate.

It supports various shapes, modes and forms. Rate and shape can be changed directly in the graph by dragging with CTRL + left mouse button.

Tips:
- Use [SetSpeedFactors] to override the rate, which is useful for live VJ setups.

AKA: lfo, oscillator, wave

See also: [AnimVec2], [AnimVec3], [TriggerAnim], [OscillateVec2], [OscillateVec3]
Also check out the [HowToAnimate] tutorial.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **OverrideTime** (Single) | If connected, used instead of the current time. |
| **Shape** (Int32) | — |
| **Rate** (Single) | Cycles per bar. |
| **Ratio** (Single) | — |
| **Phase** (Single) | Offset in cycles. |
| **Amplitude** (Single) | — |
| **Offset** (Single) | Added to the result. |
| **Bias** (Single) | Bends the curve of the selected shape. |
| **AllowSpeedFactor** (Int32) | Selects which speed factor set by [SetSpeedFactors] is applied. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Single |
| **WasHit** | System.Boolean |

