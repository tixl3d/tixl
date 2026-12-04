# BlendVector3

*in [Lib.numbers.vec3](README.md)*

Blends between any number of connected Vector3 inputs.

The integer part of F selects the input and the fractional part blends to the next one, wrapping from the last input back to the first.

See also: [LerpVec3]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Vectors** (Vector3 Required) | — |
| **F** (Single) | Blend position: 0 = first input, 1 = second, 1.5 = halfway between second and third. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Numerics.Vector3 |

