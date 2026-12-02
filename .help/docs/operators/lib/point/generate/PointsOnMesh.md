# PointsOnMesh

*in [Lib.point.generate](README.md)*

Distributes points evenly on the surface of a mesh.

The initial evaluation of the mesh is slow and should not be done on every frame.

See also: [MeshVerticesToPoints], [MeshFacesPoints], [GridPoints], [RadialPoints], [SpherePoints]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Mesh** (MeshBuffers Required) | — |
| **Count** (Int32) | — |
| **Seed** (Single) | Changes the random distribution. |
| **ExtraAttributes** (Int32) | Writes additional mesh data into the point's FX1 and FX2 attributes.<br/><br/>TexCoord: interpolated UVs of the first UV set.<br/>TexCoord2: interpolated UVs of the second UV set.<br/>VertexSelectF1 / VertexSelectF2: interpolated vertex selection (see [SelectVertices]) written into FX1 or FX2. |
| **Texture** (Texture2D) | Optional image that defines the color of the points. |
| **UseVertexSelection** (Boolean) | Defines whether an operator set in between, such as [SelectVertices], is taken into account. |
| **IsEnabled** (Boolean) | — |

## Outputs
| Name | Type |
|---|---|
| **ResultPoints** | T3.Core.DataTypes.BufferWithViews |
| **Colors** | T3.Core.DataTypes.BufferWithViews |

