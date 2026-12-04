# TransformSomePoints

*in [Lib.point.transform](README.md)*

Transforms only some of the points, selected by a repeating pattern of taken and skipped points.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Points** (BufferWithViews Required) | — |
| **Translation** (Vector3) | — |
| **Rotation** (Vector3) | — |
| **Scale** (Vector3) | — |
| **UniformScale** (Single) | — |
| **UpdateRotation** (Boolean) | — |
| **ScaleW** (Single) | — |
| **OffsetW** (Single) | — |
| **Space** (Int32) | — |
| **WIsWeight** (Boolean) | — |
| **Start** (Single) | — |
| **LengthFactor** (Single) | — |
| **Take** (Int32) | Number of consecutive points that are transformed. |
| **Skip** (Int32) | Number of consecutive points that are left unchanged after each taken group. |
| **Scatter** (Single) | — |
| **OnlyKeepTake** (Boolean) | Only outputs the taken points. |
| **TestParam** (Single) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.BufferWithViews |

