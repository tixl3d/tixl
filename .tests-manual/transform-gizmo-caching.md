---
id: transform-gizmo-caching
title: Transform Gizmos of Cached Operators
scope: output-window
tags: [gizmo, geometry, performance]
added: 2026-12-27
added-in-version: 4.5
prerequisites:
  - A project you can edit, with [CubeGeometry] -> [TransformGeometry] -> [BevelGeometry] -> [GeometryToMesh] -> [DrawMesh].
  - Playback is paused and the [DrawMesh] is pinned to the Output Window.
related-help:
  - ../.help/docs/using/ProceduralGeometry.md
---

Selecting an operator with a transform gizmo must not recompute the graph. The gizmo is drawn although its operator is
cached, and only a changed value updates the operators after it.

## Step: Dragging

**Action:**
Select the [TransformGeometry]. Move, scale and rotate it with the gizmo. During a drag, hold the mouse still for a moment.

**Expected:**
- The gizmo stays visible before, during and after each drag, and the mesh follows it.
- While the mouse is held still, the graph shows no updates for [BevelGeometry] and [GeometryToMesh].
- `Ctrl+Z` undoes each drag in one step.

## Step: Orbiting

**Action:**
With the [TransformGeometry] still selected, orbit the camera.

**Expected:**
- The gizmo sticks to the mesh without lagging behind.

## Step: Parameter editing

**Action:**
Drag a Translation value in the Parameter Window, hold the mouse still, then continue and release. Undo it. Then drag a
point of a gradient and of a curve parameter of any operator.

**Expected:**
- The render follows each change and stays idle while the mouse is held still.
- Undo restores the value from before the drag.
- Gradients and curves update while they are dragged.

## Step: Several operators

**Action:**
Add a second [TransformGeometry] to the chain, select both, then remove one from the selection.

**Expected:**
- Both gizmos are shown, then only the one of the operator that is still selected.

## Step: Two Output Windows

**Action:**
Open a second Output Window, pin the [DrawMesh] there too and orbit it to another angle. Drag the gizmo in each window.

**Expected:**
- Both windows show the gizmo at the right position, and it can be dragged in both.

## Step: Render targets

**Action:**
Insert [Camera] -> [RenderTarget] after the [DrawMesh], pin the [RenderTarget] and select the [TransformGeometry].

**Expected:**
- The gizmo is shown at the mesh, as seen by the [Camera].

## Step: Switching between geometry previews

**Action:**
Connect [QuadGeometry] -> [CustomGeometryAttribute] -> [ExtrudeCurves]. Select and pin each of them in this order, then
go back to [CustomGeometryAttribute] and [QuadGeometry] the same way.

**Expected:**
- [ExtrudeCurves] shows nothing, and its warning explains that the input has polygons instead of closed curves.
- The other two show the quad again right away, without changing a parameter.
