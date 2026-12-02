# SimBlendTo

*in [Lib.point.sim.experimental](README.md)*

Moves the points of a simulation buffer towards the positions of PointsB on every frame.

Points are paired by index. As the buffer is modified in place, use it with [PointSimulation].

See also: [BlendPoints]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **GPoints** (BufferWithViews Required) | — |
| **PointsB** (BufferWithViews Required) | — |
| **BlendFactor** (Single) | Fraction of the remaining distance moved on every frame. |
| **PairingMethod** (Int32) | — |

## Outputs
| Name | Type |
|---|---|
| **OutBuffer** | T3.Core.DataTypes.BufferWithViews |

