# RepeatMeshAtPoints

*in [Lib.mesh.generate](README.md)*

Creates a single mesh that contains a copy of the input mesh at each point.

Each copy uses the position, rotation and color of its point. The result is a regular mesh that can be modified further with mesh operators. With detailed meshes or many points, the resulting mesh can become very large; for pure rendering [DrawMeshAtPoints] is much more efficient.

AKA: copy, clone, instance, scatter

See also: [DrawMeshAtPoints], [GridRepeatMesh], [RadialRepeatMesh]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Points** (BufferWithViews Required) | Points such as [SpherePoints], [GridPoints] or [PointsOnMesh]. |
| **InputMesh** (MeshBuffers Required) | Mesh such as [LoadObj] or [TorusMesh]. |
| **Scale** (Single) | Uniform scale of each copy. |
| **ScaleFactor** (Int32) | Additionally scales each copy by a point attribute.<br/><br/>None: no extra scaling.<br/>F1: scales by the point's F1.<br/>F2: scales by the point's F2. |
| **ApplyPointScale** (Boolean) | Stretches each copy by the point's Scale attribute, e.g. set by [RandomizePoints] or [TransformPoints]. |
| **Stretch** (Vector3) | Non-uniform scale of each copy. |
| **TexCoord2Factor** (Int32) | Multiplies the V coordinate of TexCoord2 by a point attribute (None, F1 or F2).<br/><br/>Useful to desynchronize vertex animation textures, see [DisplaceMeshVAT]. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.MeshBuffers |

