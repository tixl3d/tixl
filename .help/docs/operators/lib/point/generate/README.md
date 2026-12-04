# Lib.point.generate

## Operators

- [**BoundingBoxPoints**](BoundingBoxPoints.md) — Computes the axis-aligned bounding box of the connected points and outputs it as a single point.
- [**CommonPointSets**](CommonPointSets.md) — Provides a set of useful point lists that can be used to draw shapes like crosses, cubes, quads and arrows.
- [**DoyleSpiralPoints2**](DoyleSpiralPoints2.md) — Generates points with growing sizes that can be used to draw a Doyle spiral.
- [**GridPoints**](GridPoints.md) — Creates a buffer of GPU points distributed on a rectangular or hexagonal grid.
- [**HexGridPoints**](HexGridPoints.md) — Creates a buffer of GPU points distributed on a hexagonal grid.
- [**LineCPoints**](LineCPoints.md) — CPU twin of [LinePoints]: generates points along a line with the same parameters and math as the GPU op.
- [**LinePoints**](LinePoints.md) — Define points from a source position to a direction.
- [**MeshVerticesToPoints**](MeshVerticesToPoints.md) — Creates a point at each vertex of the connected mesh.
- [**PointInfoLines**](PointInfoLines.md) — Generates a line point buffer that can visualize numerical point attribute data.
- [**PointTrail**](PointTrail.md) — Keeps previous copies of points in a cycling buffer and outputs them sorted as trails, e.g. for drawing motion trails.
- [**PointTrailFast**](PointTrailFast.md) — Keeps previous copies of points in a cycling buffer that can be used to draw trails and other effects.
- [**PointsOnImage**](PointsOnImage.md) — Uses the image brightness to emit points.
- [**PointsOnMesh**](PointsOnMesh.md) — Distributes points evenly on the surface of a mesh.
- [**RadialPoints**](RadialPoints.md) — A versatile generator of circular point sets that can create a variety of circles, spirals, helixes, etc.
- [**RepeatAtPoints**](RepeatAtPoints.md) — Repeats a buffer of GPU points at the positions provided by another buffer of points.
- [**RepetitionPoints**](RepetitionPoints.md) — Generates a list of points by repeatedly applying a transform step.
- [**RoundedRectPoints**](RoundedRectPoints.md) — Generates a closed outline of a rectangle with rounded corners as a GPU point buffer, ready for [DrawLines].
- [**SpherePoints**](SpherePoints.md) — Generates evenly distributed points on the surface of a sphere.
- [**SubdivideLinePoints**](SubdivideLinePoints.md) — Inserts additional points between line points.

---

*Auto-generated from the operator library.*
