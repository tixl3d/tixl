# GridRepeatMesh

*in [Lib.mesh.generate](README.md)*

Repeats a mesh on a 3D grid and combines the copies into a single mesh, with optional random offsets.

Internally it uses [GridPoints], [RandomizePoints] and [RepeatMeshAtPoints]. For more control or many instances, combine those operators directly or draw with [DrawMeshAtPoints].

AKA: array, clone, instance

See also: [RadialRepeatMesh], [RepeatMeshAtPoints]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputMesh** (MeshBuffers Required) | — |
| **CountX** (Int32) | — |
| **CountY** (Int32) | — |
| **CountZ** (Int32) | — |
| **Scale** (Single) | — |
| **Stretch** (Vector3) | Size of the grid along X, Y and Z. |
| **Center** (Vector3) | — |
| **OffsetCenter** (Vector3) | Pivot of the grid relative to its size. 0 centers the grid. |
| **RandomizeStrength** (Single) | Overall amount of the random offsets. |
| **RandomizePosition** (Vector3) | Random position offset per copy along X, Y and Z. |
| **RandomizeRotation** (Vector3) | Random rotation per copy in degrees around X, Y and Z. |
| **RandomPhase** (Single) | Changes the random values; can be animated. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.MeshBuffers |

