# WrapPointPosition

*in [Lib.point.transform](README.md)*

Wraps point positions around a cubic volume, e.g., around the current camera position, so points leaving one side reappear on the opposite side.

F1 is set to fade towards the edges of the volume.

See also: [WrapPoints]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **GPoints** (BufferWithViews Required) | — |
| **Position** (Vector3) | — |
| **Size** (Vector3) | — |
| **UseCameraPosition** (Boolean) | Uses the position of the current camera as center instead of Position. |
| **AddLineBreaks** (Boolean) | Turns wrapped points into separators so lines are not drawn across the volume. |

## Outputs
| Name | Type |
|---|---|
| **OutBuffer** | T3.Core.DataTypes.BufferWithViews |

