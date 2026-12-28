---
id: camera-view-cube
title: View Cube
scope: output-window
tags: [user]
added: 2026-12-28
added-in-version: 4.5
prerequisites:
  - A project with a mesh behind a [Transform] and an animated [Camera] after it. Gizmos are on.
related-help:
  - ../.help/docs/using/KeyboardShortcuts.md
---

Checks the view cube in the corner of 3D views.

## Step: Clicking and dragging

**Action:**
Show the [Transform] in the Output Window. Move the mouse over the view cube in the top right corner. Click a face, an edge and a corner. Then drag the cube.

**Expected:**
- The part under the mouse is highlighted.
- The view turns smoothly to look from there and keeps its distance.
- Dragging orbits, also when the cursor leaves the cube.
- Neither the gizmo nor the mesh is moved.

## Step: Switching the projection

**Action:**
Click a face so that the view looks straight at it. Rest the mouse on its letter, then click it twice, with a pause in between.

**Expected:**
- The letter gets brighter once the view is aligned, and a tooltip names the projection a click switches to.
- Each click switches between perspective and orthographic without turning the view.
- The letter is underlined while the view is orthographic.
- Clicking an edge or corner never switches the projection.

## Step: Scene cameras are not changed

**Action:**
Show the animated [Camera] with the camera mode "Auto". Click a corner of the cube.

**Expected:**
- The cube shows the orientation of the scene camera before the click.
- The camera menu changes to "Viewer" and the view turns, starting at the pose of the scene camera.
- The [Camera] keeps its values and gets no new keyframes.

## Step: Hiding

**Action:**
Turn "View Cube" off and on under View in the camera menu. Turn gizmos and grid off with the toolbar button. Then show an image operator. Then show a geometry and maximize its table.

**Expected:**
- There is no cube in any of these cases.
- With only the gizmos or only the grid turned off, the cube stays.
