---
id: missing-operators-preserved
title: Missing Operators Are Preserved
scope: project-loading
tags: [data-safety]
added: 2026-09-17
added-in-version: 4.3
prerequisites:
  - A user project under version control (or a copy), so file changes can be diffed.
  - The editor is closed at the start.
---

Operators whose symbol can't be found on load (missing package, deleted operator) are hidden in the
graph but stay in the `.t3` / `.t3ui` files when saving. This set simulates a missing symbol by
editing a `SymbolId` by hand.

The operator name in the warning comes from the `SymbolName` attribute, which is written on save. Save
the symbol once in the editor before starting, so the attribute exists.

## Step: Simulating a missing operator

**Action:**
With the editor closed, open the `.t3` file of a symbol in your project that has several connected
and at least one animated operator. Pick an animated child that has connections and change the last
digit of its `SymbolId`. Save the file and start the editor.

**Expected:**
- The editor starts normally.
- The console shows one warning summarising the unavailable operators, listing the project, the
  affected symbol, and the operator by **namespace and name** (not only a Guid).
- There is no "Not saving [...]" message.

## Step: Reading the startup summary

**Action:**
Right after startup (once other startup dialogs are closed), look at the "Warning: Missing Symbols"
popup. Hover and click the help icon, click the folder icon of the affected symbol, then `Show in Graph`.

**Expected:**
- The popup states how many operators in how many symbols could not be found, grouped by project,
  naming the affected symbol and the missing operator.
- The help icon opens the Pitfalls page of the documentation.
- The folder icon has a "Reveal in Explorer" tooltip and shows the symbol's `.t3` file in the file browser.
- `Show in Graph` closes the popup, opens the symbol in the graph and frames the missing operator.
- The popup does not appear again until the next start.

## Step: Seeing the gap in the graph

**Action:**
With the affected symbol open, look at the position where the edited operator used to be. Then pan away until it leaves the view.

**Expected:**
- A magenta outlined box with the operator's name and "missing" sits at the operator's position.
- Magenta wires connect it to the operators it was connected to; operators it fed still show the
  affected input line, so their height and any snapped stacks are unchanged.
- Hovering the box shows the full namespace and name and the symbol id.
- The box can't be selected or dragged.
- Once it is outside the view, a magenta marker on the graph window's border points towards it.

## Step: Editing and saving the affected symbol

**Action:**
In the affected symbol, move another operator,
change one of its parameters, and save with `Ctrl+S`.

**Expected:**
- Saving succeeds without warnings about the affected symbol.
- In a diff of the `.t3` file, the child with the edited `SymbolId` is still present with its input
  values and its `SymbolName`, its connections are still listed, and its `Animator` entries
  are still there. Only your deliberate edit shows up.
- In a diff of the `.t3ui` file, the entry for that child id still exists with its `SymbolName` and position.

## Step: Deleting and undoing

**Action:**
Right-click the magenta box and choose `Delete Missing Operator`. Then press `Ctrl+Z`, and `Ctrl+Shift+Z`
(redo), and `Ctrl+Z` again so the box is back.

**Expected:**
- The context menu shows a group named after the operator with "(Missing)".
- Deleting removes the box and its wires; the inputs it fed return to their unconnected look.
- Undo brings the box and all wires back, redo removes them again.
- After the final undo and a save, the `.t3` file still contains the child, its connections and its
  `Animator` entries.

## Step: Restoring the operator

**Action:**
Close the editor, revert the `SymbolId` edit in the `.t3` file (keep the other saved changes), and
start the editor again.

**Expected:**
- The operator is back at its original position with its parameters, connections and animation.
- Multi-input connections that included the operator are in their original order.
- No warning about unavailable operators is logged.

## Step: Saving with an unavailable output

**Action:**
Close the editor. In a copy of the project, change one digit of the `SourceSlotId` of the middle
wire on a three-wire multi-input in the `.t3` file. Leave the child IDs intact. Reopen the graph, change an
unrelated parameter and save. Close the editor, restore the original digit and reopen the graph.

**Expected:**
- While the output is unavailable, the other wires still work in order.
- The saved file keeps all three wires, including the edited `SourceSlotId`.
- Restoring the ID reconnects the middle wire exactly once, in its original position.

## Step: Disconnecting with an unavailable input

**Action:**
In a project copy, connect `[A, B, C, B]` to one multi-input. Close the editor and change all four
`TargetSlotId` values to the same unused GUID. Reopen, select B, choose **Disconnect** from the context menu and save.
Undo, redo, then undo again and save. Repeat with the target selected instead of B.

**Expected:**
- Disconnect removes both B wires when B is selected, or all four wires when the target is selected.
- Undo restores `[A, B, C, B]` on the same target in both cases.

## Step: Disconnecting a node with one missing output

**Action:**
Wire A through B to a multi-input twice. Make only the first B output wire unavailable as above.
Disconnect B, undo, then redo.

**Expected:**
- Disconnect and redo leave one wire from A. Undo restores both B wires in order.

## Step: Replacing an unbound single input

**Action:**
Make the source slot of a single input unavailable as above. Drop a different output on the node
and pick that input from the hidden-input menu. Save, undo, save again, then redo.

**Expected:**
- Undo restores the original `SourceSlotId`. Redo leaves only the replacement wire.

## Step: Duplicating a composition with repeated input wires

**Action:**
Wire `[A, B, A]` to a multi-input, where A is a composition input and B is a child output.
Make B's output unavailable as above. From the parent graph, choose **Duplicate as New Type...** and save.

**Expected:**
- The duplicate's `.t3` file keeps `[A, B, A]`, including B's unavailable `SourceSlotId`.

## Step: Duplicating with a missing child ID

**Action:**
In a project copy, change the `SourceParentOrChildId` of a wire feeding a composition output to an
unused GUID. Reopen and try **Duplicate as New Type...** in the same project.

**Expected:**
- The dialog explains that a child is missing. No duplicate is created.
