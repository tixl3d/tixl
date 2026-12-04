# CombineMeshes

*in [Lib.mesh.modify](README.md)*

Combines all connected meshes into a single mesh.

The vertex and index buffers are appended in the order of the connections.

AKA: merge, join, append

See also: [RepeatMeshAtPoints], [PickMeshBuffer]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Meshes** (MeshBuffers Required) | — |
| **IsEnabled** (Boolean) | If disabled, the combined buffers are no longer updated. |

## Outputs
| Name | Type |
|---|---|
| **CombinedMesh** | T3.Core.DataTypes.MeshBuffers |

