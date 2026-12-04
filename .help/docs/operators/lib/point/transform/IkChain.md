# IkChain

*in [Lib.point.transform](README.md)*

Applies FABRIK inverse kinematics on the GPU so chains of points reach towards target points.

Experimental. Use [Once] to initialize.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Points** (BufferWithViews Required) | — |
| **Tolerance** (Single) | — |
| **MaxIterations** (Int32) | — |
| **Reset** (Boolean) | Initialize the ik chain |
| **Targets** (BufferWithViews) | — |
| **Influence** (Single) | Influence of the targets. |
| **PointsPerChain** (Int32) | Set this value for multiple inverse kinematic chains. |
| **AngleConstraint** (Int32) | — |
| **MaxBendAngle** (Single) | — |
| **TargetRotation** (Boolean) | The last point get the rotation of its target. |
| **DirectionBias** (Vector3) | The chain will bend towards this direction |

## Outputs
| Name | Type |
|---|---|
| **OutBuffer** | T3.Core.DataTypes.BufferWithViews |

