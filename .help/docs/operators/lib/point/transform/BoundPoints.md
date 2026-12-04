# BoundPoints

*in [Lib.point.transform](README.md)*

Clamps point positions into a box, so points outside are moved onto its nearest surface.

AKA: clamp, constrain, limit

See also: [WrapPoints], [BoundingBoxPoints]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Points** (BufferWithViews) | — |
| **Position** (Vector3) | Center of the box. |
| **Size** (Vector3) | — |
| **UniformScale** (Single) | Multiplies the Size. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.BufferWithViews |

