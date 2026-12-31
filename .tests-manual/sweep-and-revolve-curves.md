---
id: sweep-and-revolve-curves
title: Sweep and Revolve Curves
scope: geometry
tags: [regression]
added: 2026-12-28
added-in-version: 4.5
prerequisites:
  - An empty project is open.
related-help:
  - ../.help/docs/using/ProceduralGeometry.md
---

Verifies that `[SweepCurves]` moves a profile along a path and `[RevolveCurves]` turns one around an axis, as closed and correctly lit geometry.

## Step: Sweep a tube

**Action:**
Connect an `[NGonCurve]` with a large Radius to Path and one with a small Radius to Profile of `[SweepCurves]`, then add `[GeometryToMesh]` ->
`[DrawMesh]` and pin it. Look at the Stats of the `[SweepCurves]` output. Then animate Rotation and change Twist.

**Expected:**
- A ring without a visible seam, lit from outside. The Stats show Surface closed.
- Rotation turns the profile smoothly around the path.
- With a Twist other than a multiple of 360, the operator shows a warning and uses the closest full turn.

## Step: Corners, ends and scale

**Action:**
Use an open path with a corner, e.g. a point list through `[PointsToGeometry]`, and a square profile. Change Caps, Segments and
ScaleCurve, and set PartPer to Segment with an `[ExplodeGeometry]` behind it.

**Expected:**
- The corner is mitered and the profile keeps its width on both sides of it.
- Caps None opens both ends, the other two close them.
- With enough Segments, the thickness follows ScaleCurve. Where the curve is 0, the surface ends in a point.
- With PartPer Segment, each straight piece moves on its own and is closed.

## Step: Sweep letters

**Action:**
Connect `[StringToCurves]` with a text such as `B8o` to Profile. Set SetSides to `IsSide` and add `[SetGeometryColor]` with Selection `IsSide`.

**Expected:**
- The letters follow the path and their holes stay open.
- Only the walls are colored.

## Step: Revolve a solid

**Action:**
Connect a small `[NGonCurve]` to `[RevolveCurves]` and raise Radius from 0. Change Axis, StartAngle and EndAngle, also to an EndAngle below StartAngle.

**Expected:**
- At Radius 0 there is a sphere-like solid and a warning that the profile crosses the axis. Once Radius is larger than the profile, the warning is
  gone and there is a complete torus.
- With less than 360 degrees both ends are closed. The surface is lit from outside in both directions and for both axes.
- The Stats show Surface closed in all cases.

## Step: Revolve an open outline

**Action:**
Connect an open curve, e.g. the contour of a vase through `[PointsToGeometry]`, once with both ends on the axis and once away from it.

**Expected:**
- With both ends on the axis the surface is closed, and the Stats show Surface closed.
- Away from the axis it stays open at the ends. The outside is lit in both cases, whichever way the curve was drawn.
