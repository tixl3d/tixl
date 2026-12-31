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
Orbit with the right button, fly with it and WASD, click the view cube and drag with the left button over the geometry.

**Expected:**
- None of them changes the selection.

## Step: Orthographic and default controls

**Action:**
Switch to Orthographic Mode, look at the geometry from an angle, and move the mouse slowly across it. Click elements. Repeat it with a geometry of size 0.01, zoomed in. Then choose "Left Mouse Orbits" and click again.

**Expected:**
- The highlight follows the element under the mouse and doesn't flicker.
- With "Left Mouse Orbits", clicks don't select anything.

## Step: Picking into [SelectGeometry]

**Action:**
Choose "Left Mouse Selects". Connect [CubeGeometry] -> [SelectGeometry] -> [BevelGeometry]. Select [SelectGeometry] and look at it in the
Output Window. Choose Edges at the top left, click an edge, Ctrl+click two more, then undo and redo. Select [BevelGeometry].

**Expected:**
- The first click sets Domain to Edges, Mode to Pattern and Pattern to the index of the edge. A message tells that the operator now
  selects what you pick.
- Ctrl+click adds and removes edges in Pattern. Each click is one undo step, and the highlight follows.
- [BevelGeometry] bevels only these edges.

**Action:**
Select [SelectGeometry] again, set Mode to Range and click next to the geometry. Then Ctrl+click a face with Domain at Primitives.

**Expected:**
- Selecting the operator or changing Domain switches the view to that domain.
- The click next to the geometry doesn't change the range. With Mode at Pattern, it clears the pattern.
- Ctrl+click keeps the faces of the range and adds the clicked one.
- With something connected to Pattern, clicking only shows a message.
- While another operator is selected, clicking doesn't change [SelectGeometry].

## Step: Edges by volume

**Action:**
Connect [CubeGeometry] (Segments 8, 8, 8) -> [SelectGeoByVolume] with Domain at Edges and FallOff at 0.5. Then add a [TransformGeometry].

**Expected:**
- The selected edges are highlighted in the view, weakly selected ones more faintly.
- [TransformGeometry] moves the points of the selected edges.

## Step: Growing and converting

**Action:**
Connect [CubeGeometry] (Segments 8, 8, 8) -> [SelectGeometry] -> [GrowSelection] -> [ConvertSelection] -> [BevelGeometry]. Pick a face in
the middle of a side with [SelectGeometry]. Look at [GrowSelection] with Steps at 1, 2, 0 and -1, and with both options of Across. Then set
Include of [ConvertSelection] to each option, with Domain at Edges and at Points.

**Expected:**
- Each step adds one row of faces. Across at Edges grows a diamond, at Corners a square. Steps -1 leaves nothing of a single face.
- Border selects the outline of the selected faces, FullyInside only the edges or points inside of it, Touching both.
- [BevelGeometry] bevels only the selected edges.
- Without a selection before them, both operators show a warning and pass the geometry on.
