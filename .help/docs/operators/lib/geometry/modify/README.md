# Lib.geometry.modify

## Operators

- [**BevelGeometry**](BevelGeometry.md) — Bevels the edges of a geometry: faces are inset, edges become rounded profile strips, vertices become corner patches.
- [**CombineGeometry**](CombineGeometry.md) — Appends several geometries into one, keeping their curves, polygons and attributes.
- [**DisplaceGeometry**](DisplaceGeometry.md) — Displaces geometry points along their normals by a ScalarField sampled at each point, scaled by Amount.
- [**ExtrudeCurves**](ExtrudeCurves.md) — Fills closed curves into solid geometry and optionally extrudes them with a bevel - the way from [StringToCurves] to solid 3D text. The result is CPU geometry, so put [GeometryToMesh] after it to draw it.
- [**FilterGeometry**](FilterGeometry.md) — Keeps the points, primitives or parts of a geometry whose float attribute is above a threshold, e.g. only what [SelectGeometry] selected; Invert removes them instead.
- [**MergeCurves**](MergeCurves.md) — Merges overlapping closed curves into clean outlines, e.g. letters whose strokes cross or the dot of an i that overlaps the T next to it.
- [**MergeVertices**](MergeVertices.md) — Welds points that lie closer than a tolerance into one point.
- [**OffsetCurves**](OffsetCurves.md) — Grows or shrinks curve outlines by moving every contour sideways by a fixed distance.
- [**SubdivideCurves**](SubdivideCurves.md) — Splits long curve segments into shorter ones while keeping short segments intact.
- [**SubdivideGeometry**](SubdivideGeometry.md) — Splits every polygon of a geometry into quads and optionally smooths it, from linear (Smoothness 0) to Catmull-Clark (1).
- [**TriangulateGeometry**](TriangulateGeometry.md) — Converts all N-gon faces of a geometry into triangles (fan triangulation for convex faces), remapping corner attributes and part ranges.
- [**VoronoiFracture**](VoronoiFracture.md) — Fractures a geometry into Voronoi cells around seed points.

---

*Auto-generated from the operator library.*
