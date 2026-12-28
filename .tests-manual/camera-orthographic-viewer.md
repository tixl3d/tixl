---
id: camera-orthographic-viewer
title: Orthographic Viewer
scope: output-window
tags: [user]
added: 2026-12-28
added-in-version: 4.5
prerequisites:
  - A project with a mesh behind a [Transform], shown in the Output Window without a scene camera. Gizmos are on.
related-help:
  - ../.help/docs/using/KeyboardShortcuts.md
---

Checks the view without perspective of the Output Window's own camera.

## Step: Switching keeps the framing

**Action:**
Orbit so that several sides of the mesh are visible. Open the camera menu in the toolbar and choose View, "Orthographic Mode", then choose it again.

**Expected:**
- Parallel edges and grid lines are drawn parallel while it is on.
- The object at the center of the view stays in place and about as large.

## Step: Navigating

**Action:**
Turn it on. Orbit, pan and use the wheel. With "Left Mouse Orbits", press W and S. Zoom in very close to the mesh.

**Expected:**
- All of them work. W, S and the wheel zoom.
- Orbiting doesn't change the zoom.
- The front of the mesh isn't cut away when zoomed in.

## Step: Grid in the background

**Action:**
Press 1, 2 and 3, then orbit a little.

**Expected:**
- Each view shows the grid behind the mesh.
- After orbiting, the grid is on the floor again.

## Step: Gizmos

**Action:**
Select the [Transform]. Drag an axis, a plane and the center in the modes Move, Rotate and Scale. Press 1 to look along an axis and drag the center handle in Move and Scale.

**Expected:**
- The gizmo keeps its size on screen at every zoom.
- The mesh follows the cursor.
- The rings of Rotate are faded on the far side.

## Step: Scene cameras are left alone

**Action:**
Add a [Camera] after the [Transform] and show it. Use the camera modes "Auto" and "Viewer".

**Expected:**
- "Auto" shows the scene camera with perspective.
- "Viewer" shows the orthographic view.

## Step: The view is kept

**Action:**
Save, restart TiXL and open the project again.

**Expected:**
- The view is still orthographic.
