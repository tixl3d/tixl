# PlaceGeometryAtPoints

*in [Lib.geometry.transform](README.md)*

Copies a prototype geometry to every point of a CPU point list, one part per point.

Each point's position, orientation and scale place its copy (UseOrientation / UseScale switch the latter two off). With UseColor the point color becomes a part-domain Color attribute, which [GeometryToMesh] applies per copy. The index of the source point is stored as the SourcePoint part attribute and as the part's seed index, so per-point data can be joined back later. Separator points are skipped; parts of the prototype are flattened into the copy. Corner normals are rotated with the copy.

Works with any CPU point source ([ScatterPointsInVolume], [LineCPoints], [RadialCPoints], [ReadPointsFromGpu]); pair with [GeometryToMeshChunks] to animate the copies on the GPU afterwards.

AKA: instance, scatter geometry, copy to points, place in slots

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Geometry** (Geometry Required) | — |
| **Points** (StructuredList Required) | — |
| **UseOrientation** (Boolean) | Rotates each copy by its point orientation. |
| **UseScale** (Boolean) | Scales each copy by its point scale. |
| **UseColor** (Boolean) | Stores the point color as part Color attribute. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Geometry |
| **InstanceCount** | System.Int32 |

