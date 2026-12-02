# Lib.geometry.convert

## Operators

- [**CurvesToCPoints**](CurvesToCPoints.md) — Flattens curves into a CPU point list, one polyline per contour, separated by separator points.
- [**CurvesToPoints**](CurvesToPoints.md) — Flattens curves into GPU points for drawing lines, one polyline per contour, separated by separator points.
- [**FillCurves**](FillCurves.md) — Fills the closed curves of a geometry with flat polygons, holes included, for example to turn [StringToCurves] into flat letters.
- [**GeometryToMesh**](GeometryToMesh.md) — Compiles CPU-side procedural geometry into GPU mesh buffers for rendering with [DrawMesh].
- [**GeometryToMeshChunks**](GeometryToMeshChunks.md) — Compiles geometry parts into one mesh buffer with a chunk per part, for instancing with [DrawMeshChunks].
- [**SliceGeometryToCurves**](SliceGeometryToCurves.md) — Cuts geometry with one or more parallel planes and returns the outlines of the cuts as curves.

---

*Auto-generated from the operator library.*
