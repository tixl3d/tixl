# SimDirectionalOffset

*in [Lib.point.sim](README.md)*

Offsets the points of a simulation buffer along a direction on every frame.

As the buffer is modified in place, the offset accumulates over time; use it with [PointSimulation]. A draw operator like [DrawPoints], [DrawLines] or [DrawMeshAtPoints] is needed to make the points visible.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **GPoints** (BufferWithViews) | — |
| **Direction** (Vector3) | Offset per frame. |
| **Amount** (Single) | Multiplier for Direction. |
| **RandomAmount** (Single) | Randomly increases the offset per point by up to this factor. |
| **Mode** (Int32) | Legacy: Offsets the positions directly.<br/>EncodeInRotation: Adds the offset to a velocity encoded in the length of the rotation quaternion, as used by legacy simulations. |
| **ShowGizmo** (GizmoVisibility) | Defines if and how the gizmo is shown in the Output View |

## Outputs
| Name | Type |
|---|---|
| **OutBuffer** | T3.Core.DataTypes.BufferWithViews |

