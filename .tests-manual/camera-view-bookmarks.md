---
id: camera-view-bookmarks
title: View Bookmarks
scope: output-window
tags: [user]
added: 2026-12-28
added-in-version: 4.5
prerequisites:
  - A project with a mesh behind a [Transform], shown in the Output Window with the camera mode "Viewer".
related-help:
  - ../.help/docs/using/KeyboardShortcuts.md
---

Checks storing views on digit keys, centering with F, and the display options of the View menu.

## Step: Defaults

**Action:**
Click into the 3D view and press 1, 2 and 3. Click into the graph and press 1.

**Expected:**
- The view looks from the front, side and top and keeps its distance and projection.
- In the graph, 1 selects the operator bookmark and the 3D view doesn't turn.

## Step: Store and remove

**Action:**
Orbit, switch to Orthographic Mode and press Shift+4. Switch back to perspective, move the view and press 4. Open View in the camera menu. Restart TiXL and press 4. Then press Shift+4 twice.

**Expected:**
- 4 returns to the stored view, including its projection, also after the restart.
- The menu lists it as "Custom (Orthographic)" under Bookmarks. Views along an axis are named after their side.
- A message tells when a view is stored and removed.

## Step: Selected camera

**Action:**
Add a [Camera], select it and pin the [Transform]. Click into the 3D view and press 2, then 4. Undo twice.

**Expected:**
- Position, Target and Roll of the [Camera] change to the shown view. Its field of view doesn't.
- Undo restores each step.

## Step: F

**Action:**
Move the [Transform], select it, and press F twice over the 3D view. Show a geometry, select a face and press F.

**Expected:**
- The first F centers the operator without turning the view, the second one resets the view.
- The selected face is centered and fills most of the view.

## Step: Gizmos, grid and overlays

**Action:**
In the View menu, turn "Show Gizmos" and "Show Grid" off and on separately. Show a geometry and open "Preview Overlays".

**Expected:**
- Each one only affects gizmos or grid.
- "Preview Overlays" holds the options of the button in the toolbar. It is disabled for other outputs.
