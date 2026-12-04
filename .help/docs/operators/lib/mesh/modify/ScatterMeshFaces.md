# ScatterMeshFaces

*in [Lib.mesh.modify](README.md)*

Moves, rotates and shrinks the individual faces of a mesh around their centers.

Similar to [DisplaceMesh], but it transforms whole faces instead of vertices, so the faces keep their shape. It works best on meshes without shared vertices, e.g. after [SplitMeshVertices]; with shared vertices neighboring faces pull on each other and create artifacts.

AKA: explode, shatter, disintegrate

See also: [SplitMeshVertices], [SelectVertices]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputMesh** (MeshBuffers) | — |
| **Direction** (Int32) | Direction in which the faces are moved.<br/><br/>Surface: along the face normal, offset by the noise.<br/>Noise: along the noise vector.<br/>Center: away from the mesh origin. |
| **Amount** (Single) | Overall strength of all effects. |
| **Rotate** (Single) | Random rotation of each face around its center. |
| **Push** (Single) | Moves all faces along the direction. |
| **Shrink** (Single) | Scales the faces towards their centers. 1 collapses them. |
| **Scatter** (Single) | Moves each face by a random distance along the direction. |
| **Distort** (Single) | Moves the vertices of each face by random amounts along the direction, which distorts the faces. |
| **NoiseAmount** (Single) | Amount of the noise added to the direction. |
| **NoiseFrequency** (Single) | — |
| **NoisePhase** (Single) | Moves through the noise; can be animated. |
| **NoiseVariation** (Single) | Random noise offset per face. |
| **UseVertexSelection** (Boolean) | Weights the effect per face by the average selection of its vertices, e.g. from [SelectVertices]. |
| **AmountDistribution** (Vector3) | Scales the noise per axis. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.MeshBuffers |

