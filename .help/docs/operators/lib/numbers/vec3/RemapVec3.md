# RemapVec3

*in [Lib.numbers.vec3](README.md)*

Remaps a Vector3 from one value range to another.

This can be useful for conforming vectors to a range or for inverting components.

See also: [Remap], [RemapVec2]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Value** (Vector3) | — |
| **RangeInMin** (Vector3) | — |
| **RangeInMax** (Vector3) | — |
| **RangeOutMin** (Vector3) | — |
| **RangeOutMax** (Vector3) | — |
| **Mode** (Int32) | Normal: no limits.<br/>Clamped: limits the result to the output range.<br/>Modulo: wraps the result by the size of the output range. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Numerics.Vector3 |

