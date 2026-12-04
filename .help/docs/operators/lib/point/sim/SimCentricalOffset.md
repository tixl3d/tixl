# SimCentricalOffset

*in [Lib.point.sim](README.md)*

Pushes the points of a simulation buffer away from a center, or pulls them towards it, on every frame.

The offset per frame is Amount / distance^DecayExponent, clamped to MaxAcceleration. As the buffer is modified in place, the offset accumulates over time; use it with [PointSimulation].

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **GPoints** (BufferWithViews) | — |
| **Center** (Vector3) | — |
| **MaxAcceleration** (Single) | Limits the offset per frame to avoid extreme jumps close to the center. |
| **Amount** (Single) | Strength of the offset. Negative values pull the points towards the Center. |
| **DecayExponent** (Single) | How quickly the effect decreases with distance. 2 behaves like gravity. |
| **ShowGizmo** (GizmoVisibility) | — |

## Outputs
| Name | Type |
|---|---|
| **OutBuffer** | T3.Core.DataTypes.BufferWithViews |

