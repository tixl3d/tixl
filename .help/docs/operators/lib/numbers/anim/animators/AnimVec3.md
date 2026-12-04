# AnimVec3

*in [Lib.numbers.anim.animators](README.md)*

Generates a repetitive LFO-like Vec3 signal synced to the current BPM rate.

It supports various shapes, modes and forms. Rate and shape can be changed directly in the graph by dragging with CTRL + left mouse button.

Tips:
- Use [SetSpeedFactors] to override the rate, which is useful for live VJ setups.

See also: [AnimValue], [AnimVec2], [TriggerAnim], [OscillateVec2], [OscillateVec3]
Also check out the [HowToAnimate] tutorial.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **OverrideTime** (Single) | — |
| **Shape** (Int32) | — |
| **Rates** (Vector3) | — |
| **RateFactor** (Single) | — |
| **Phases** (Vector3) | — |
| **Amplitudes** (Vector3) | — |
| **AmplitudeFactor** (Single) | — |
| **Offsets** (Vector3) | — |
| **Bias** (Single) | — |
| **Ratio** (Single) | — |
| **AllowSpeedFactor** (Int32) | — |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Numerics.Vector3 |

