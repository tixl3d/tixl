---
id: geometry-picking
title: Selecting Geometry Elements in the View
scope: output-window
tags: [user]
added: 2026-12-28
added-in-version: 4.5
prerequisites:
  - A geometry with several faces, like a beveled [CubeGeometry], shown in the Output Window with its sidebar closed.
  - View, Camera Control, "Left Mouse Selects" in the camera menu.
related-help:
  - ../.help/docs/using/KeyboardShortcuts.md
---

Checks hovering and clicking elements of a geometry in the 3D view.

## Step: Hover and click

**Action:**
Choose Primitives, Points, Vertices, Edges and Parts in turn. Move the mouse over the geometry and click some elements. Then open the sidebar with the button at the top left and repeat it.

**Expected:**
- The element under the mouse is highlighted.
- Choosing them doesn't open the sidebar.
- A click selects the element. With the sidebar open, the table scrolls to its row.
- Elements on the hidden side can't be selected.
- With more than 100,000 quads, elements are not highlighted while hovering but can still be clicked.

## Step: Several elements

**Action:**
Ctrl+click other elements and one that is already selected. Then click next to the geometry.

**Expected:**
- Ctrl+click adds and removes single elements.
- The click next to the geometry clears the selection.

## Step: Steering the camera

**Action:**
Orbit with Alt+left drag, fly with the right button, click the view cube and drag with the left button over the geometry.

**Expected:**
- None of them changes the selection.

## Step: Orthographic and default controls

**Action:**
Switch to Orthographic Mode, look at the geometry from an angle, and move the mouse slowly across it. Click elements. Repeat it with a geometry of size 0.01, zoomed in. Then choose "Left Mouse Orbits" and click again.

**Expected:**
- The highlight follows the element under the mouse and doesn't flicker.
- With "Left Mouse Orbits", clicks don't select anything.
