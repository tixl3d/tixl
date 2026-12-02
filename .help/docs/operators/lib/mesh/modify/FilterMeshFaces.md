# FilterMeshFaces

*in [Lib.mesh.modify](README.md)*

Picks a subset of the faces of a mesh based on start index, step and count or percentage.

Every picked face gets its own three vertices, so the result has no shared vertices (like after [SplitMeshVertices]) and its size is known without reading back from the GPU. Vertices that are not used by any picked face are dropped. Count can exceed the number of incoming faces; indices then wrap around and faces are repeated.

AKA: delete faces, remove faces, reduce mesh, thin out

See also: [FilterPoints], [SplitMeshVertices], [ScatterMeshFaces], [MeshFacesPoints]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputMesh** (MeshBuffers Required) | — |
| **Count** (Int32) | Number of faces in the result. Ignored while Percentage is 0 or larger. |
| **Percentage** (Single) | Fraction of the incoming faces to keep. When 0 or larger it replaces Count; 1 keeps as many faces as the input has, -1 disables it. |
| **StartIndex** (Int32) | Index of the first picked face. |
| **Step** (Single) | Distance in face indices between picked faces. |
| **ScatterSelect** (Single) | Randomly offsets the picked face indices. |
| **Seed** (Int32) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.MeshBuffers |

