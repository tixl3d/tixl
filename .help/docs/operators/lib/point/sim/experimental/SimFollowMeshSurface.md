# SimFollowMeshSurface

*in [Lib.point.sim.experimental](README.md)*

Moves the points of a simulation buffer towards and along the surface of a mesh.

As the buffer is modified in place, use it with [PointSimulation]. For particles see [FollowMeshSurfaceForce].

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Points** (BufferWithViews Required) | — |
| **Speed** (Single) | — |
| **RandomSpeed** (Single) | — |
| **Spin** (Single) | — |
| **RandomSpin** (Single) | — |
| **SurfaceDistance** (Single) | — |
| **ScatterSurfaceDistance** (Single) | — |
| **IsEnabled** (Boolean) | — |
| **Mesh** (MeshBuffers Required) | — |
| **Phase** (Single) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.BufferWithViews |

