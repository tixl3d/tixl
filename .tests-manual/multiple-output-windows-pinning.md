---
id: multiple-output-windows-pinning
title: Pinning with Multiple Output Windows
scope: output-window
tags: [output-window, pinning]
added: 2026-11-30
added-in-version: 4.4
prerequisites:
  - A project with at least three operators that produce an image, e.g. [RadialGradient], [Blob] and [LinearGradient].
  - Two Output Views are open (Window → Output View → New Output View) and both are visible side by side.
---

Covers which output window the pin key, the output toolbar and the Parameter Window pin to when several output windows are open.

## Step: P pins to the primary output window

**Action:**
Select [RadialGradient] in the graph and tap `P`. Then select [Blob] and tap `P` again.

**Expected:**
- Both times the first Output View (the one that was open before the second was added) is pinned and shows the selected operator.
- The second Output View never changes its pin when you press `P`.

## Step: The primary stays the same after closing and reopening windows

**Action:**
Close the first Output View, open a new Output View, then select [LinearGradient] and tap `P`.

**Expected:**
- The newly opened window takes the first window's place as primary and is the one that gets pinned.
- Pressing `P` repeatedly with different selections always targets the same window.

## Step: The toolbar play icon pins to its own window

**Action:**
Pin the second Output View with its pin icon. Select a different operator in the graph and click the play icon next to the pin icon in the second Output View's toolbar.

**Expected:**
- The second Output View now shows the newly selected operator; the primary window is unchanged.
- The play icon is greyed out while the selection is already pinned or nothing is selected.
- The tooltip of the pin and play icons lists the `P` shortcut only in the primary window.

## Step: Picking the output window from the Parameter Window

**Action:**
Select an operator, then click the play icon in the Parameter Window's header and hover each entry of the menu that opens.

**Expected:**
- A menu titled "Pin to Output" lists "Output View 1", "Output View 2", ... and shows the `P` shortcut next to the primary one.
- While an entry is hovered, its output window is outlined in blue.
- Clicking an entry pins the operator to that window and marks the entry with a checkmark the next time the menu opens; clicking a checked entry unpins it.

## Step: A single output window keeps the direct toggle

**Action:**
Close all but one Output View. Click the play icon in the Parameter Window header twice.

**Expected:**
- No menu opens; the first click pins the selected operator, the second unpins it.
