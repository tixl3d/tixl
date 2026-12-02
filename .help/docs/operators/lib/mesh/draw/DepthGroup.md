# DepthGroup

*in [Lib.mesh.draw](README.md)*

Applies distance-based LOD and frustum and depth culling to grouped mesh draws.

Mode defaults to Both. Ordinary opaque draws run first and supply depth. Direct [DrawMeshLod] inputs then render front to back by their LOD centers. Transparent draws belong in a separately ordered pass.

AKA: occlusion, visibility, frustum

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Draws** (Command Required) | Opaque draw commands and direct [DrawMeshLod] outputs that share the same camera and depth target. |
| **Mode** (Int32) | None uses full detail. Culling rejects objects outside the frustum or behind opaque depth. LOD selects detail by distance. Both combines LOD and culling. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |
