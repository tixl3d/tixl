---
id: curve-input-range
title: Curve Range of Curve Parameters
scope: parameter-window
tags: [user]
added: 2026-12-27
added-in-version: 4.5
prerequisites:
  - A project with a new operator of your own that has a Curve input. Combine a [CurvesToTexture] into a new type and publish its Curves parameter.
related-help: []
---

A curve parameter can declare which range its operator uses. The curve editor
then shows, marks and limits that range.

## Step: Set the range to Normalized X

**Action:**
Select the operator, open the settings of its curve parameter and set
**Curve Range** to `Normalized X`. Return to the parameters.

**Expected:**
- The curve shows the complete range from 0 to 1 on both axes.
- The areas left of 0 and right of 1 are dimmed. Above 1 and below 0 are not.

## Step: Drag a point into a corner

**Action:**
Drag the last point far beyond the top right corner, then slowly back to
the horizontal line at 1.

**Expected:**
- The point never leaves the right edge.
- It can go above 1, and snaps to exactly 1 when it comes close.

## Step: Drag several points together

**Action:**
Hold `Alt` and click the curve to add a point in the middle. Select the two
rightmost points with a rubber band, then drag them to the right.

**Expected:**
- The points stop when the first one reaches the edge.
- They keep their distance to each other.

## Step: Drag a point onto the end point

**Action:**
Click the empty area to deselect, then drag the middle point beyond the right edge and back.

**Expected:**
- The point stops right next to the end point.
- Both points still exist when you drag it back.

## Step: Clamp both axes

**Action:**
Drag the last point above 1, set **Curve Range** to `Normalized XY` and look
at the curve before moving the point.

**Expected:**
- The point stays where it was, and the view includes it.
- All four sides outside of 0..1 are dimmed.
- Once dragged, the point stays within 0..1 on both axes.

## Step: Drag a tangent

**Action:**
Show the output of the operator in the output window. Select a point of the
curve and drag one of its tangent handles, then undo.

**Expected:**
- The output follows while you drag.
- Undo restores the curve and the output.

## Step: Edit in the popup

**Action:**
Open the curve popup with the icon at the top left of the curve. Resize the
popup, zoom in with the mouse wheel, then press `F`.

**Expected:**
- While resizing, the complete range stays visible.
- Zooming works, and `F` returns to the complete range.

## Step: Keep the setting

**Action:**
Save, restart TiXL and select the operator again.

**Expected:**
- The parameter still has the same **Curve Range**.
