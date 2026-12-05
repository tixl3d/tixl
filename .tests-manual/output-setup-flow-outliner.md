---
id: output-setup-flow-outliner
title: Output Setup — Flow Outliner Strip
scope: output-window
tags: [projection-mapping]
added: 2026-09-05
added-in-version: 4.3
prerequisites:
  - A writable project is open whose active setup has at least one SendToOutput with content, one surface mapped to an output, and one patch (the "Output Setup — Patches" set builds this).
  - The graph window and one output window are visible; the output window is at least 1200 px wide.
---

Covers Phase B.2–B.4 of the UI restructuring: the left setup panel is replaced by the
**Flow Outliner**, a strip under the output canvas with columns along the content flow and
connections drawn between the items along the routing. Its header row is the window's toolbar.

## Step: The strip opens with the send op

**Action:**
Click the SendToOutput op in the graph window.

**Expected:**
- A strip appears at the **bottom** of the output window, under the canvas, with a header
  row (a dotted grip, the setup name with a chevron in an outlined control, the canvas'
  toolbar with **Board · Straight · Output**, a collapse chevron at the right) and four
  columns headed **CONTENT · SURFACES · OUTPUTS · LOCAL BINDINGS**. The output window's own
  toolbar is gone while the strip shows.
- The CONTENT column lists the "SendToOutput" item with "Slice 1" indented under it; SURFACES
  lists "Surface 1"; OUTPUTS lists "P1" with "Patch 1" indented under it; LOCAL BINDINGS one
  dimmed item per display of this machine, labelled "Local / Display N" with its resolution.
- Nothing docks to the left of the canvas anymore.

## Step: Clicking the send op reopens the setup

**Action:**
1. With the SendToOutput op still selected, press **O** to close the strip, then click the
   same op once in the graph.
2. Press **P** with the op selected, so the output window is pinned to it and the strip closes.
   Click the op once again.
3. Click an op that is not a SendToOutput.

**Expected:**
- After 1 and 2: the strip opens again, although the selection didn't change. After 2 the pin
  icon is still there.
- After 3: the strip stays open and the window keeps showing the Board or canvas it was on.

## Step: Reveal the setup file

**Action:**
Click the setup name in the strip's header and choose **Reveal in Explorer**.

**Expected:**
- A file manager window opens on the project's `.meta/Setups` folder with `<setup name>.setup.json`
  selected. The menu closes and the setup is unchanged.

## Step: Splitter and collapse

**Action:**
1. Drag the strip's top edge upward by about 100 px, then downward past the middle of the
   window; then drag the dotted grip at the header's left the same way.
2. Click the chevron at the right end of the header, then click it again.
3. Click **Close** at the right end of the header; then click the "Output Setup" button at
   the left of the toolbar that reappears.

**Expected:**
- After 1: the strip grows and the canvas shrinks accordingly; the height stops at a
  minimum (header plus a few items) and a maximum (about two thirds of a 900 px window).
  The grip resizes the same way, and hovering it lights the strip's top edge.
- After 2: the strip collapses to its header row and the canvas takes the space; the
  second click restores the previous height.
- After 3: the strip disappears entirely, the window's own toolbar returns with the list
  icon; clicking it brings the strip back at its previous height and the toolbar goes again.

## Step: The project remembers the strip's height

**Action:**
1. Drag the strip's top edge upward by about 100 px and release.
2. Save the project with Ctrl+S, close the editor and start it again with the same project.
3. Open the output setup.

**Expected:**
- The strip opens at the height from step 1, not at its default. A project saved before this existed opens at the default.

## Step: Right-drag scrolls the list

**Action:**
With more rows than fit, press the right mouse button over the columns and drag up and down;
then right-click a row without dragging.

**Expected:**
- The list pans with the drag, like the parameter popup.
- No context menu opens from the drag; the plain right-click still opens the row's menu.

## Step: The header's "+" adds what the columns don't list

**Action:**
Click the **+** left of the **?** at the right end of the header, and pick **Add Reference
Image**; then use it again for **Add Person** → **Man Pointing**.

**Expected:**
- The menu offers exactly those two, each with a tooltip saying what it is for.
- Both land on the Board and are selected in turn, exactly as the Board's own right-click
  menu does it. No column gains a row — these belong to the Board, which is why they have
  no column "+" of their own.
- Ctrl+Z removes each again.

## Step: Items behave as the panel items did

**Action:**
1. Hover the "Surface 1" item in the SURFACES column, then the "SendToOutput" item in the
   CONTENT column.
2. Click the "Patch 1" item in the OUTPUTS column, then right-click it.
3. Drag the "SendToOutput" item (CONTENT) onto the "P1" item (OUTPUTS).
4. Right-click "P1" → **Add Patch**, then drag "SendToOutput" onto "P1" again.

**Expected:**
- After 1: with "Surface 1" hovered, its connections to "Slice 1" and to "P1" turn fully
  opaque and thicker. With "SendToOutput" hovered nothing changes on the connections (they
  attach to its slice, not to it). Items carry no trailing icons or routing text anymore; only
  a plug's resolution and an output's "unbound" remain as status.
- After 2: "Patch 1" is selected and the Parameter window shows the Patch card; the context
  menu offers Use on Surface, Duplicate, Rename, Delete.
- After 3: no second patch appears — "Patch 1" is re-fed instead (its connection now comes from
  the send's slice), because a drop replaces the target's input rather than stacking a second
  full-canvas layer over it.
- After 4: with two patches under "P1" the drop can no longer tell which one was meant, so it
  adds "Patch 3" as a new full-canvas layer.

## Step: Connections follow the routing

**Action:**
1. Look at the strip with nothing hovered.
2. Hover the "Surface 1" item, then click the "Slice 1" item.
3. Collapse the "P1" item with its chevron, then expand it again.
4. Right-click "P1" → **Split into 2×2**, then Ctrl+Z.

**Expected:**
- After 1: faint curves run from the right edge of "Slice 1" to the left edge of "Surface 1"
  and of "Patch 1" (in the texture colour, magenta), from "Surface 1" to "P1" (green), and
  from "P1" to "Local / Display 1" (gray) if it is bound; if it is not, "P1" carries the
  muted status "unbound" at its right end and no curve. Lines pass under the items, never
  over them.
- After 2: the curves touching "Surface 1" turn fully opaque and thicker while hovered; with
  "Slice 1" selected, both of its curves stay emphasized.
- After 3: while "P1" is collapsed, the curve from "Slice 1" ends at "P1" itself; expanded,
  it ends at "Patch 1" again.
- After 4: four curves fan out from "Slice 1" to "Patch 1" … "Patch 4", one per tile; the
  undo returns to one.

## Step: Items show that they can be dragged

**Action:**
1. Look at the right edge of "Surface 1" and "Local / Display 1" with nothing hovered.
2. Hover "Surface 1", then select it and hover it again.
3. Press on "Surface 1" and drag about 200 px to the right, without releasing; then move the
   mouse left of the item, and release over empty space in the gap between two columns.

**Expected:**
- After 1: "Surface 1" has a small dot in its kind colour on its right edge; "Local / Display 1"
  has none, as nothing follows it.
- After 2: the dot grows smoothly while hovered and shrinks again afterwards. The selected item
  also gets brighter while hovered.
- After 3: a temporary curve follows the mouse from the item's right edge, or from its left edge
  once the mouse is left of it. It disappears on release and no connection is added.

## Step: Pills are always visible

**Action:**
Look at the strip with nothing selected; hover an item; select it.

**Expected:**
- Every item is a rounded pill in its kind's hue at rest: a faint fill and a half-opaque
  outline (content magenta, surfaces green, outputs and plugs gray). Hovering lifts the fill
  and outline; selecting fills the pill solid. Nothing turns blue.

## Step: Kind colours

**Action:**
Look at the column headers, then click the "Slice 1" item, then the "Surface 1" item, then
the "SendToOutput" item.

**Expected:**
- The CONTENT header is tinted magenta, SURFACES green, OUTPUTS gray. A selected content or
  slice item fills magenta, a selected surface fills green, a selected output fills gray;
  hovering tints the item in the same colour.
- No row grows an arrow in a left gutter for any selection, and no row shifts sideways as the
  selection moves. Connecting is the drag, and the curves say what feeds what.

## Step: Del deletes the selection

**Action:**
1. Click the last patch item under "P1", then press Del with the mouse still over the strip.
2. Click "Patch 1", then double-click it to start renaming, press Del while the name field is
   active, then Escape.
3. Press Ctrl+Z.

**Expected:**
- After 1: that patch is gone from under "P1". Backspace does the same as Del. On a CONTENT item either key
  deletes its SendToOutput op from the graph along with its slices, and one Ctrl+Z brings op, slices and routes
  back, also when other items were selected with it.
- After 2: Del only edits the text; "Patch 1" survives.
- After 3: it is back.

## Step: Routing survives a delete in the graph

**Action:**
1. In the graph window, select the SendToOutput op whose slice "Surface 1" shows and press Del.
2. Press Ctrl+Z.
3. Press Del on the op again. In the strip, right-click its CONTENT item and choose **Remove**.
4. Press Ctrl+Z.

**Expected:**
- After 1: the op is gone from the graph. Its CONTENT item stays, dimmed, with the status "op missing", and the curve to
  "Surface 1" stays. "Surface 1" shows no content.
- After 2: the op is back, the status is gone, and "Surface 1" shows its content again.
- After 3: the CONTENT item and its slices are gone, and "Surface 1" no longer has a curve from CONTENT.
- After 4: the "op missing" item and the curve to "Surface 1" are back.

## Step: Routing survives Combine

**Action:**
1. Make sure a second setup exists that also routes this op: open the setup switcher, duplicate the setup, and switch back
   to the original.
2. In the graph window, select only the SendToOutput op, right-click it, and combine it into a new symbol.
3. In the setup switcher, switch to the duplicate.

**Expected:**
- After 2: the CONTENT item keeps its name and its curves, no "op missing" status appears, and "Surface 1" keeps showing the content.
- After 3: the duplicate shows the same: the same item and curves, with content on "Surface 1".

## Step: A missing content item connects to an op

**Action:**
1. In the graph window, select the SendToOutput op whose slice "Surface 1" shows and press Del. Its CONTENT item now reads
   "op missing".
2. Right-click that item and choose **Create SendToOutput**.
3. Press Ctrl+Z. The item reads "op missing" again.
4. In the graph, add a new SendToOutput op and connect a texture to it. A second CONTENT item appears.
5. Drag the second CONTENT item onto the "op missing" item.
6. Press Ctrl+Z.

**Expected:**
- After 2: a new SendToOutput op with the item's name is selected in the graph. The "op missing" status is gone, the curve to "Surface 1"
  stays, and "Surface 1" stays empty until the op's texture input is connected.
- After 3: that new op is gone from the graph.
- After 5: one CONTENT item remains, without the status, with the curve to "Surface 1". "Surface 1" shows the new op's texture.
- After 6: both CONTENT items and the "op missing" status are back.

## Step: A setup moves to another project

**Action:**
1. Close the editor. Copy this project's `.meta/Setups/Setup 1.setup.json` into the `.meta/Setups` folder of a second project that has a
   SendToOutput op, naming the copy `Moved.setup.json`.
2. Open both projects, focus the second one, and choose "Moved" in the setup switcher.
3. Right-click the "op missing" item and choose **Remove**, then press Ctrl+Z.
4. Drag the second project's own CONTENT item onto the "op missing" item.
5. Focus the first project.

**Expected:**
- After 2: "Surface 1", the output and its corners match the first project. CONTENT lists the second project's op, plus the first project's
  op as an "op missing" item with its curve to "Surface 1".
- After 3: the item's menu offered **Remove** and **Create SendToOutput**, not **Delete**, and the first project's op still exists.
- After 4: "Surface 1" shows the second project's content.
- After 5: the first project's setup and op are unchanged.

## Step: Bindings column reflects the machine

**Action:**
Drag the output item onto "Local / Display 1". Then right-click that display item and choose
**Unbind**.

**Expected:**
- While bound, the "Local / Display 1" item is no longer dimmed; the output item's "unbound"
  status is gone and a gray curve joins the two.
- After unbinding both revert. Clicking a bindings item selects nothing; right-clicking it
  opens the plug's own menu (see the "Local Bindings, Streams and Help" set for the rest).

## Step: CONTENT follows the active composition

**Action:**
In `_agentTests` (or any project), open an op, tick **Composition** in its composition settings and put a
[SendToOutput] inside a child op of it. Leave a second [SendToOutput] outside, at the project root.
1. Navigate into the composition's child op.
2. Click the send's CONTENT item.
3. Navigate back up to the project root.
4. Select the send inside the composition and tick its **ExposeToParents** parameter.

**Expected:**
- After 1: CONTENT lists only the send inside the composition, also while viewing its child op. The
  root's send is not listed, and its Board card is gone.
- After 2: the graph opens the op that holds the send, selects it and frames it.
- After 3: only the root's send is listed; the nested composition keeps its send to itself. The root's
  send kept its slices and routing.
- After 4: CONTENT at the project root lists both sends. Inside the composition it still lists only its own send.
