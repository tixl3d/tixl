# Lib.point.transform

## Operators

- [**BoundPoints**](BoundPoints.md) — Clamps point positions into a box, so points outside are moved onto its nearest surface.
- [**FindClosestPointsOnMesh**](FindClosestPointsOnMesh.md) — Finds the closest position on a mesh for each point.
- [**IkChain**](IkChain.md) — Applies FABRIK inverse kinematics on the GPU so chains of points reach towards target points.
- [**MovePointsToCurveSpace**](MovePointsToCurveSpace.md) — Transforms points into a curved space defined by another set of points.
- [**OrientPoints**](OrientPoints.md) — Rotates points so that their z-axis points towards a target position, the screen or the camera.
- [**OrientPointsToMovement**](OrientPointsToMovement.md) — Rotates points so that their z-axis points in the direction they moved since the last frame.
- [**PolarTransformPoints**](PolarTransformPoints.md) — Reprojects points from a rectangular space to a radial coordinate system.
- [**ReorientLinePoints**](ReorientLinePoints.md) — Aligns the orientation of line points so that their z-axis points along the line.
- [**SnapPointsToGrid**](SnapPointsToGrid.md) — Moves points towards the center of their grid cell, i.e., snaps them onto a grid.
- [**SnapToPoints**](SnapToPoints.md) — Moves each point of PointsA towards the point with the same index in PointsB if their distance is below a threshold.
- [**SoftTransformPoints**](SoftTransformPoints.md) — Transforms points inside a volume with a soft falloff. Experimenting with different FallOff parameters can provide a wide variety of effects.
- [**TransformFromClipSpace**](TransformFromClipSpace.md) — Transforms point positions and rotations with the camera-to-world matrix of the current camera.
- [**TransformPoints**](TransformPoints.md) — Transforms incoming points with translation, rotation, scale and shearing.
- [**TransformSomePoints**](TransformSomePoints.md) — Transforms only some of the points, selected by a repeating pattern of taken and skipped points.
- [**WrapPointPosition**](WrapPointPosition.md) — Wraps point positions around a cubic volume, e.g., around the current camera position, so points leaving one side reappear on the opposite side.
- [**WrapPoints**](WrapPoints.md) — Wraps point positions into a box: points leaving one side reappear on the opposite side.

---

*Auto-generated from the operator library.*
