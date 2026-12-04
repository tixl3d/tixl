# ReorientLinePoints

*in [Lib.point.transform](README.md)*

Aligns the orientation of line points so that their z-axis points along the line.

The current point orientation is used as reference to avoid discontinuities of an up vector.

See also: [OrientPoints], [ResampleLinePoints]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Points** (BufferWithViews Required) | — |
| **Amount** (Single) | — |
| **Center** (Vector3) | — |
| **UpVector** (Vector3) | — |
| **WIsWeight** (Boolean) | — |
| **Flip** (Boolean) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.BufferWithViews |

