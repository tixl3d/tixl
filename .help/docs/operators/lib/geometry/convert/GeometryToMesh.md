# GeometryToMesh

*in [Lib.geometry.convert](README.md)*

Compiles CPU-side procedural geometry into GPU mesh buffers for rendering with [DrawMesh].

Triangulates N-gon faces, resolves corner attributes (normals, UVs, colors) into packed vertices, and computes the tangent basis. Closed curves, e.g. text from [StringToCurves], are filled flat and drawn as well (FillCurves); parts that already have polygons, like extruded text that kept its curves, aren't filled again. Buffers are reused and only re-uploaded when the input geometry changes.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Geometry** (Geometry) | Geometry whose polygons are compiled. Closed curves are filled flat with FillCurves; open curves are ignored. |
| **FillCurves** (Boolean) | Fills closed curves flat and draws them with the polygons, e.g. text from [StringToCurves] without an extrusion. Turn off to draw only polygons; for control over the fill use [FillCurves]. |
| **MergeDuplicateVertices** (Boolean) | Merges output vertices that repeat an earlier one with the same position, normal, UVs and color, e.g. the face corners [FillCurves] creates. Reduces the vertex buffer and the size of exported .obj files; the tangent basis of the first vertex is kept. |
| **Selection** (String) | — |

## Outputs
| Name | Type |
|---|---|
| **Buffers** | T3.Core.DataTypes.MeshBuffers |

