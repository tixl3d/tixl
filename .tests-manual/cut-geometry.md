---
id: cut-geometry
title: Cut Geometry with a Plane
scope: geometry
tags: [regression]
added: 2026-12-28
added-in-version: 4.5
prerequisites:
  - An empty project is open.
related-help:
  - ../.help/docs/using/ProceduralGeometry.md
---

Verifies that `[CutGeometry]` removes one side of a plane and closes the opening.

## Step: Cut a solid

**Action:**
Connect `[CubeGeometry]` -> `[CutGeometry]` -> `[GeometryToMesh]` -> `[DrawMesh]` and pin `[DrawMesh]`. Select `[CutGeometry]`, move and rotate
the plane with its gizmo, and turn Flip off and on. Then pin `[CutGeometry]` and open the Stats of its output.

**Expected:**
- Half of the cube is gone. The opening is closed by a flat, correctly lit face, at any position and angle.
- Flip shows the other half.
- The Stats show Boundary edges 0. With FillCut off, the cube is hollow and the Stats show Boundary edges along the cut.
- Moving the plane past the cube shows either the complete cube or a warning that the cut removed everything.

## Step: Holes and several openings

**Action:**
Replace the cube with `[StringToCurves]` -> `[ExtrudeCurves]`, enter a text such as `B80 oi`, and move the plane through the letters. Set Rotation Y to
90, so the plane lies parallel to the front of the letters.

**Expected:**
- Every letter is closed at the cut on its own, also where it is cut into several pieces.
- Parallel to the front, the insides of B, 8, 0 and o stay open.

## Step: Color and bevel the cut

**Action:**
Add `[SetGeometryColor]` with Selection `IsCut` behind `[CutGeometry]`. Then set SetCutEdges to `IsCutEdge` and add a `[BevelGeometry]` with
Selection `IsCutEdge` and a small Width. Add a second `[CutGeometry]` with another Rotation after the first one.

**Expected:**
- Only the new faces are colored.
- Only the edges along the cut are rounded.
- With two cuts, the faces of both are colored.

## Step: Models with gaps, and curves

**Action:**
Cut a closed model from `[LoadObjGeometry]`. Then cut an open one, e.g. a `[CubeGeometry]` without one of its faces (`[SelectGeometry]` ->
`[FilterGeometry]`), across its gap. Finally connect `[StringToCurves]` directly to `[CutGeometry]`.

**Expected:**
- The closed model is filled, without a warning.
- The open one stays open at the gap, and `[CutGeometry]` shows a warning about it.
- Curves are cut and stay open, without a warning.
