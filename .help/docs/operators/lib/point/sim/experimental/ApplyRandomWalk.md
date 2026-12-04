# ApplyRandomWalk

*in [Lib.point.sim.experimental](README.md)*

Moves the points of a simulation buffer in random steps and turns, like a random walk.

While TriggerStep is enabled, every point steps along its local X axis with the probability StepRatio, and stepping points turn around their local Z axis with the probability TurnRatio. As the buffer is modified in place, use it with [PointSimulation].

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **GPoints** (BufferWithViews Required) | — |
| **TriggerStep** (Boolean) | While enabled, a step is applied on every frame. |
| **StepWidth** (Single) | Step length along the local X axis of the point. |
| **TurnAngle** (Single) | Turn angle in degrees around the local Z axis. Left or right is chosen randomly. |
| **StepRatio** (Single) | Probability (0..1) that a point moves in a step. |
| **TurnRatio** (Single) | Probability (0..1) that a moving point also turns. |
| **RandomStepWidth** (Single) | Random additional step length. |
| **RandomRotateAngle** (Single) | Random additional turn angle in degrees. |
| **AreaEdgeRange** (Vector2) | — |
| **AreaCenter** (Vector2) | — |
| **Seed** (Int32) | — |
| **IsEnabled** (Boolean) | — |

## Outputs
| Name | Type |
|---|---|
| **OutBuffer** | T3.Core.DataTypes.BufferWithViews |

