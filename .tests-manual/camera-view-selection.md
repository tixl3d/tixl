---
id: camera-view-selection
title: Look at Selection
scope: output-window
tags: [user]
added: 2026-12-28
added-in-version: 4.5
prerequisites:
  - A [CubeGeometry] with a rotated [TransformGeometry], selected and shown in the Output Window with its sidebar open.
related-help:
  - ../.help/docs/using/KeyboardShortcuts.md
---

Checks looking straight at elements selected in the table of a geometry.

## Step: Look at a face

**Action:**
Choose Primitives in the sidebar and select one row. Press Shift+F over the view. Repeat it for another row, then use "Look at Selection" under View in the right-click menu.

**Expected:**
- The view turns smoothly and looks straight at the face, with its center in the middle.
- The grid lies on the face, with its lines horizontal and vertical.

## Step: Edges and points

**Action:**
Select two neighboring edges and press Shift+F. Do the same with three points, then with a single edge.

**Expected:**
- The view looks at the plane they span, from the side it was on.
- For the single edge nothing moves, and the console says what to select.

## Step: Back to the floor

**Action:**
Orbit, then press 1. Press Shift+F again, then F twice. Clear the selection and open the right-click menu.

**Expected:**
- Orbiting keeps the grid on the face.
- 1 moves the grid back to the floor.
- The first F centers the selection, the second one resets the view and the grid.
- Without a selection, the menu item is disabled.
