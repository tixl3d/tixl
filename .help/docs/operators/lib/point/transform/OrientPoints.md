# OrientPoints

*in [Lib.point.transform](README.md)*

Rotates points so that their z-axis points towards a target position, the screen or the camera.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Points** (BufferWithViews Required) | — |
| **Amount** (Single) | — |
| **AmountFactor** (Int32) | — |
| **Target** (Vector3) | Target position. |
| **UpVector** (Vector3) | — |
| **Flip** (Boolean) | — |
| **OrientationMode** (Int32) | — |
| **WIsWeight** (Boolean) | Deprecated. Please use AmountFactor |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.BufferWithViews |

