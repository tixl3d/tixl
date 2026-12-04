# VoronoiFracture

*in [Lib.geometry.modify](README.md)*

Fractures a geometry into Voronoi cells around seed points.

Works on polygons; curve primitives pass through unchanged and come after all parts.

Each cell becomes one part (pivot at its seed), built by clipping the mesh against the bisector planes between seeds and capping the cuts. Surface corners keep their interpolated normals; cap faces are flat and carry a Selection attribute of 1 for downstream styling. Use [ScatterPointsInVolume] to generate seeds.

Closed input meshes yield closed chunks whose volumes add up to the input. Details smaller than 0.1% of the mesh size are merged during the cut (weld tolerance), so very fine geometry may lose a sliver. Open input meshes stay open along their original border.

AKA: shatter, break, cells, destruction

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Geometry** (Geometry Required) | — |
| **Points** (StructuredList Required) | Seed points, one cell per point. |
| **Async** (Boolean) | Computes the result on a background thread. The previous result stays visible until the new one is ready. |
| **FillInterior** (Boolean) | Treats the mesh as a closed solid and fills cut faces that run through the inside without touching the surface. Disable it for open or non-manifold meshes where the inside test misfires. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Geometry |
| **HasChanged** | System.Boolean |

