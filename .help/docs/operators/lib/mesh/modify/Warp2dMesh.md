# Warp2dMesh

*in [Lib.mesh.modify](README.md)*

Warps a mesh on the XY plane by mapping a source quad onto a target quad.

Both point lists must contain four corner points in circular order (e.g. top left, top right, bottom right, bottom left). Each vertex is located inside the source quad and moved to the corresponding position inside the target quad; Z is kept. Vertices outside the source quad are clamped to its border. Useful for corner pinning in projection mapping, e.g. with a [QuadMesh].

AKA: cornerpin, keystone, perspective

See also: [MoveMeshToPointLine]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputMesh** (MeshBuffers Required) | — |
| **Points** (BufferWithViews) | Four corner points of the source quad. |
| **TargetPoints** (BufferWithViews) | Four corner points of the target quad, in the same order. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.MeshBuffers |

