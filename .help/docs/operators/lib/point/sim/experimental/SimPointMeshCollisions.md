# SimPointMeshCollisions

*in [Lib.point.sim.experimental](README.md)*

Simulates collisions of points with a mesh.

This is very expensive with large meshes (more than about 100 faces).

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **PointsA_** (BufferWithViews) | — |
| **Bouncyness** (Single) | — |
| **ClampAccelleration** (Single) | — |
| **Damping** (Single) | — |
| **IsEnabled** (Boolean) | — |
| **Mesh** (MeshBuffers Required) | — |

## Outputs
| Name | Type |
|---|---|
| **OutBuffer** | T3.Core.DataTypes.BufferWithViews |

