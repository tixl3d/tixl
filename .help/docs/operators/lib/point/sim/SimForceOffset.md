# SimForceOffset

*in [Lib.point.sim](README.md)*

Pushes or pulls the points of a simulation buffer within a spherical area and adds a constant gravity offset on every frame.

As the buffer is modified in place, the offset accumulates over time; use it with [PointSimulation]. A draw operator like [DrawPoints], [DrawLines] or [DrawMeshAtPoints] is needed to make the points visible.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **GPoints** (BufferWithViews) | — |
| **Center** (Vector3) | Defines the position of the Force |
| **Radius** (Single) | Points within this distance from Center are fully affected. |
| **RadiusFallOff** (Single) | Distance beyond Radius over which the effect fades out. 0 creates a hard edge. |
| **RadialForce** (Single) | Strength of the push away from Center. Negative values pull the points towards it. |
| **UseWForMass** (Single) | — |
| **Variation** (Single) | — |
| **Gravity** (Vector3) | Constant offset applied to all affected points on every frame. |
| **ForceDecayRate** (Single) | How quickly the radial force decreases with distance from Center. |
| **IsEnabled** (Boolean) | Toggles the Force off / on |

## Outputs
| Name | Type |
|---|---|
| **OutBuffer** | T3.Core.DataTypes.BufferWithViews |

