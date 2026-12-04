# WrapPoints

*in [Lib.point.transform](README.md)*

Wraps point positions into a box: points leaving one side reappear on the opposite side.

AKA: repeat, modulo, tile

See also: [WrapPointPosition], [BoundPoints]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Points** (BufferWithViews) | — |
| **Position** (Vector3) | Center of the box. |
| **Size** (Vector3) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.BufferWithViews |

