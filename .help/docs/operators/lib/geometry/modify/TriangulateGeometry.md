# TriangulateGeometry

*in [Lib.geometry.modify](README.md)*

Converts all N-gon faces of a geometry into triangles (fan triangulation for convex faces), remapping corner attributes and part ranges.

Works on polygons; curve primitives pass through unchanged and come after all parts.

Rendering triangulates implicitly in [GeometryToMesh] - use this op when downstream geometry operations need triangles explicitly.

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Geometry |

