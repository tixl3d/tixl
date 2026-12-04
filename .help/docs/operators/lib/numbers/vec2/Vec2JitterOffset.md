# Vec2JitterOffset

*in [Lib.numbers.vec2](README.md)*

Returns a sub-pixel jitter offset between -0.5 and 0.5 from a Halton(2,3) sequence.

The sequence repeats every SampleCount steps; 8 or 16 are typical. Useful for temporal anti-aliasing or progressive rendering.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Seed** (Int32) | Step in the sequence, e.g. a frame counter. |
| **SampleCount** (Int32) | Length of the repeating sequence. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Numerics.Vector2 |

