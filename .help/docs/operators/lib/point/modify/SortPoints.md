# SortPoints

*in [Lib.point.modify](README.md)*

Sorts points by distance to the camera, so that distant sprites can be drawn first and closer ones get blended correctly.

The sorting is progressive and converges over multiple frames.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Points** (BufferWithViews Required) | — |
| **CameraReference** (Object Required) | — |
| **SortingSpeed** (Single) | — |
| **Ascending** (Boolean) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.BufferWithViews |
| **DebugView** | T3.Core.DataTypes.Texture2D |

