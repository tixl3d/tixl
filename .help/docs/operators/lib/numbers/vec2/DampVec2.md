# DampVec2

*in [Lib.numbers.vec2](README.md)*

Damps (smooths) an incoming Vector2 over time.

See also: [DampVec3], [Damp], [SpringVec2], [EaseVec2]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Value** (Vector2) | — |
| **Damping** (Single) | — |
| **Method** (Int32) | LinearInterpolation: blends toward the target by Damping per frame. 0 means no damping; 1 freezes the value.<br/><br/>DampedSpring: critically damped spring that never overshoots. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Numerics.Vector2 |

