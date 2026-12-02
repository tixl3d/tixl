# CubeMesh

*in [Lib.mesh.generate](README.md)*

Generates a box mesh with configurable subdivisions and UV layouts.

It can be rendered with [DrawMesh], [DrawMeshUnlit], [DrawMeshHatched] and others, or used as a source for points with [MeshVerticesToPoints] or [PointsOnMesh]. To import meshes from other programs use [LoadObj].

AKA: box

Also check out the [HowToDrawThings] tutorial.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Segments** (Int3) | Number of subdivisions along X, Y and Z. |
| **Stretch** (Vector3) | Size along X (width), Y (height) and Z (depth). |
| **Scale** (Single) | — |
| **Pivot** (Vector3) | Offsets the mesh relative to its rotation and scaling center, in units of the box size.<br/><br/>E.g. 0, 0.5, 0 places the bottom of the box at the center so it grows upwards. |
| **Center** (Vector3) | Moves the mesh after rotation. |
| **Rotation** (Vector3) | Rotation in degrees. |
| **BevelWidth** (Single) | Radius of the rounded or chamfered edges, scaled with Scale. 0 keeps the edges sharp.<br/><br/>The width is limited to half of the smallest side. |
| **BevelSides** (Int32) | Number of segments that form the bevel of an edge. 1 gives a simple chamfer. |
| **BevelFlatness** (Single) | Shape of the bevel profile: 0 is a round arc, 1 a flat chamfer with hard edges. |
| **TexCoord** (Int32) | UV layout of the faces.<br/><br/>Default: each side uses the full 0..1 range.<br/>Rows: unwraps the six sides into a 3x2 grid.<br/>CubeMap: unwraps the sides into a cross layout.<br/>CubeMapForSquare: cross layout fitted into a square texture. |
| **Margin** (Single) | Padding around the UV islands of TexCoord. |
| **TexCoord2** (Int32) | UV layout written to the second UV set. Same modes as TexCoord. |
| **Margin2** (Single) | Padding around the UV islands of TexCoord2. |

## Outputs
| Name | Type |
|---|---|
| **Data** | T3.Core.DataTypes.MeshBuffers |

