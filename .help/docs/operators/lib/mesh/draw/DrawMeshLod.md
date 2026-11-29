# DrawMeshLod

*in [Lib.mesh.draw](README.md)*

Selects mesh detail by camera distance.

Each tier accepts a [DrawMesh] or [DrawMeshUnlit] command, or a mesh rendered with vertex colors. MediumDistance and LowDistance set the switch points. A standalone draw uses LOD. A [DepthGroup] supplies the mode for grouped draws.

AKA: LOD, level of detail

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **HighMesh** (MeshBuffers) | Full-detail mesh for None, Culling and nearby LOD views. |
| **MediumMesh** (MeshBuffers) | Optional mesh used from MediumDistance onward. |
| **LowMesh** (MeshBuffers) | Optional mesh used from LowDistance onward. |
| **MediumDistance** (Single) | World-space distance at which MediumMesh begins. |
| **LowDistance** (Single) | World-space distance at which LowMesh begins. Values below MediumDistance use MediumDistance. |
| **LodCenter** (Vector3) | Local-space point measured from the active camera. Defaults to the object origin. |
| **RepeatedMeshCount** (Int32) | Leave at 0 for automatic detection. A mesh supplied directly by [RepeatMeshAtPoints] uses one copy per point. For other meshes, enter the number of copies per tier, or use 1 to choose one level of detail for the whole mesh. Per-copy LOD needs the same copies in the same order across tiers, with equal-sized triangle ranges within each tier. |
| **HighDraw** (Command) | A direct [DrawMesh] or [DrawMeshUnlit] command supplies this tier's geometry and material. Takes priority over HighMesh. |
| **MediumDraw** (Command) | A direct [DrawMesh] or [DrawMeshUnlit] command supplies this tier's geometry and material. Takes priority over MediumMesh. |
| **LowDraw** (Command) | A direct [DrawMesh] or [DrawMeshUnlit] command supplies this tier's geometry and material. Takes priority over LowMesh. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |
