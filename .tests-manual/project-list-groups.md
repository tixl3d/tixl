---
id: project-list-groups
title: Project list order and groups
scope: project-structure
tags: [projects, hub]
added: 2026-12-05
added-in-version: 4.4
prerequisites:
  - At least three user projects, e.g. `Alpha`, `Beta` and `Gamma`, and no project groups yet.
  - The editor shows the project hub.
related-help:
  - ../.help/references/topics/ui/ProjectPanel.md
---

Verifies the recent-first order of the project list, creating and editing groups, and that groups survive a restart.

## Step: Recent projects first

**Action:**
Open `Gamma`, go back to the hub, then open `Alpha` and go back to the hub again.

**Expected:**
- `Alpha` is at the top of the list, `Gamma` right below it.
- The list is flat: no group headers.

## Step: Create a group

**Action:**
Right-click `Beta` → **Move to Group** → **New Group...**. Type `Old`, press Enter.

**Expected:**
- A header `OLD 1` appears below the ungrouped projects, with `Beta` beneath it.
- The header title is small, in capitals and muted, and starts on the same vertical line as the project names.
- The name field was focused right away; pressing Escape instead of Enter would have kept the name `New Group`.

## Step: Header hover, collapse and drop

**Action:**
Hover the `OLD` header, then click it. Then drag `Gamma` onto the header and release.

**Expected:**
- Only while hovered, the header shows a faint background and a drag grip at its right end.
- Clicking collapses the group: the chevron points right and `Beta` is hidden.
- While dragging, a tooltip shows the project name and the header highlights under the mouse.
- After the drop the count is `2`; `Gamma` did not open.

## Step: Reorder and rename groups

**Action:**
Create a second group `Shows` with `Alpha` through its context menu. Drag the `SHOWS` header by its title upward past `OLD`, then drag it back down by the grip at its right end, and up again by its title. Right-click `SHOWS` → **Rename**, type `Live`, press Enter.

**Expected:**
- When the drag starts, all groups collapse but the dragged header stays where it was; the headers above it close up toward it.
- The dragged header follows the mouse and stays under the pointer, even after several swaps. The other headers glide into their new slots; none of them shows a hover background.
- After releasing, the groups expand as before, `LIVE` is above `OLD`, and neither group was collapsed or expanded by the drag.
- The up-down cursor only shows over the grip.

## Step: Move to Group menu

**Action:**
Right-click any project → **Move to Group**.

**Expected:**
- The submenu lists `Live` and `Old`, a separator line, then **No Group** and **New Group...**.
- The project's current group has a checkmark.

## Step: Delete a group and restart

**Action:**
Right-click the `LIVE` header → **Delete Group**. Restart TiXL.

**Expected:**
- `Alpha` moves back to the ungrouped projects at the top; no project is removed.
- After the restart the remaining group `Old`, its collapsed state and its projects are unchanged.
