# PadVec2Range

*in [Lib.numbers.vec2](README.md)*

Extends a value range given as a Vector2 (X = min, Y = max) around its center.

This can be useful for adding space around the value range of plotted outputs.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **A** (Vector2) | Range to pad, X = min, Y = max. |
| **UniformScale** (Single) | Scales the range around its center. |
| **GuaranteedRange** (Vector2) | If not (0, 0), the range is extended to include this range. |
| **ClampMinExtend** (Single) | Minimum distance of min and max from the center. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Numerics.Vector2 |

