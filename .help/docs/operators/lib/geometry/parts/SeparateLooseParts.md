# SeparateLooseParts

*in [Lib.geometry.parts](README.md)*

Splits a geometry into separate parts, one per connected component (loose part).

Works on polygons; curve primitives pass through unchanged and come after all parts.

The pivot of each new part is set to its volume centroid, which works best for closed meshes. Use it before [GeometryToMeshChunks] or [ExplodeGeometry] to animate the pieces individually.

AKA: split, islands, components

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Geometry |
| **PartCount** | System.Int32 |

