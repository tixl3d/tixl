# GetGeometryStats

*in [Lib.geometry.analyze](README.md)*

Measures a geometry: counts, bounds, signed volume, watertightness and how long pulling the input took.

Stats are recomputed only when the geometry changes. Volume is positive for outward-facing closed solids; Boundary edges = 0 means watertight. Report bundles everything as text, e.g. for a text display or the console.

AKA: geometry info, mesh statistics, debug, measure

## Outputs
| Name | Type |
|---|---|
| **Report** | System.String |
| **PointCount** | System.Int32 |
| **FaceCount** | System.Int32 |
| **TriangleCount** | System.Int32 |
| **PartCount** | System.Int32 |
| **BoundsMin** | System.Numerics.Vector3 |
| **BoundsMax** | System.Numerics.Vector3 |
| **Size** | System.Numerics.Vector3 |
| **Volume** | System.Single |
| **BoundaryEdges** | System.Int32 |
| **EvaluationMs** | System.Single |

