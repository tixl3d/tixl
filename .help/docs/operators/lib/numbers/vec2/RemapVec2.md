# RemapVec2

*in [Lib.numbers.vec2](README.md)*

Remaps a Vector2 from one value range to another.

This can be useful for conforming vectors to a range or for inverting components.

See also: [Remap], [RemapVec3]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Value** (Vector2) | — |
| **RangeInMin** (Vector2) | — |
| **RangeInMax** (Vector2) | — |
| **RangeOutMin** (Vector2) | — |
| **RangeOutMax** (Vector2) | — |
| **Mode** (Int32) | Normal: no limits.<br/>Clamped: limits the result to the output range.<br/>Modulo: wraps the result by the size of the output range. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Numerics.Vector2 |

