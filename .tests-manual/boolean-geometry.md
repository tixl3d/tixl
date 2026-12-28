---
id: boolean-geometry
title: Boolean and Solidify Geometry
scope: geometry
tags: [new-feature]
added: 2026-12-28
added-in-version: 4.5
prerequisites:
  - An empty project is open.
related-help:
  - ../.help/docs/using/ProceduralGeometry.md
---

Verifies combining solids with `[BooleanGeometry]` and merging overlapping parts with `[SolidifyGeometry]`.

## Step: Cutting a corner

**Action:**
Add a `[CubeGeometry]` and connect it to **Geometry** of a new `[BooleanGeometry]`. Add a second `[CubeGeometry]`,
move it by `(0.5, 0.5, 0.5)` with a `[TransformGeometry]` and connect that to **OtherGeometries**. Pin the
`[BooleanGeometry]`.

**Expected:**
- The first cube is missing one corner. The three walls of the notch are visible from outside, not see-through.
- The operator shows no warning.

## Step: Switching the operation

**Action:**
Set **Operation** to `Union`, then to `Intersect`, then back to `Subtract`.

**Expected:**
- `Union` shows both cubes as one shape, `Intersect` only the small cube they share.

## Step: Animating the cut

**Action:**
Drag the translation of the `[TransformGeometry]` slowly through the first cube, also to where faces lie exactly on
each other, e.g. `(1, 0, 0)`.

**Expected:**
- The cut follows without flickering, missing faces or errors in the log.

## Step: Coloring the cut

**Action:**
Move the second cube back to `(0.5, 0.5, 0.5)`. Append a `[SetGeometryColor]`, choose a red color and set its
**Selection** to `IsCut`.

**Expected:**
- Only the three walls of the notch are red.

## Step: Engraving text

**Action:**
Replace the second cube with `[StringToCurves]` and `[ExtrudeCurves]` with a small **Bevel**, and scale the first cube
to a plate that the letters only reach into.

**Expected:**
- The letters are engraved with clean edges, including the holes of letters like `A` or `8`.
- The shading of the plate's front face stays flat, without dark triangles.

## Step: Computing in the background

**Action:**
Turn on **Async** and drag a parameter of the text.

**Expected:**
- The editor stays responsive. The previous result stays visible until the new one appears.

## Step: Shapes that aren't closed

**Action:**
Connect a `[StringToCurves]` with `[FillCurves]` to **OtherGeometries** instead of the text solids.

**Expected:**
- The plate stays unchanged, and the operator shows a warning that the other geometries aren't solids.
- Nothing crashes and the log shows no errors.

## Step: Merging overlapping parts

**Action:**
Combine three `[CubeGeometry]` that overlap, each moved by a different `[TransformGeometry]`, with a
`[CombineGeometry]`. Append `[SolidifyGeometry]` and then `[BevelGeometry]`. Bypass the `[SolidifyGeometry]` and
enable it again.

**Expected:**
- With `[SolidifyGeometry]` the bevel also runs along the edges where the cubes meet.
- Without it every cube is bevelled on its own.
- The **Stats** view of `[SolidifyGeometry]` reports a watertight shape.
