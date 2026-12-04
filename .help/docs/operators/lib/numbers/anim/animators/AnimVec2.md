# AnimVec2

*in [Lib.numbers.anim.animators](README.md)*

Generates a repetitive LFO-like Vec2 signal synced to the current BPM rate.

It supports various shapes, modes and forms. Rate and shape can be changed directly in the graph by dragging with CTRL + left mouse button.

Tips:
- Use [SetSpeedFactors] to override the rate, which is useful for live VJ setups.

See also: [AnimValue], [AnimVec3], [TriggerAnim], [OscillateVec2], [OscillateVec3]
Also check out the [HowToAnimate] tutorial.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **OverrideTime** (Single) | — |
| **Shape** (Int32) | — |
| **Rates** (Vector2) | — |
| **RateFactor** (Single) | — |
| **Phases** (Vector2) | — |
| **Amplitudes** (Vector2) | — |
| **AmplitudeFactor** (Single) | — |
| **Offsets** (Vector2) | — |
| **Bias** (Single) | — |
| **Ratio** (Single) | — |
| **AllowSpeedFactor** (Int32) | — |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Numerics.Vector2 |

