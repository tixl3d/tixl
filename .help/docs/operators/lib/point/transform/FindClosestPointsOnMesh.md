# FindClosestPointsOnMesh

*in [Lib.point.transform](README.md)*

Finds the closest position on a mesh for each point.

Useful to visualize scan effects and to display complex details. The example shows the necessary structure.

Needs points such as [GridPoints] or [SpherePoints], a mesh such as [LoadObj] or [TorusMesh], and [DrawPoints], [DrawLines] or similar to become visible.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Points** (BufferWithViews) | — |
| **Mesh** (MeshBuffers Required) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.BufferWithViews |

