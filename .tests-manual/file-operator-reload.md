---
id: file-operator-reload
title: Reload project images and meshes
scope: graph-window
tags: [user, essential, edge]
added: 2026-12-03
added-in-version: 4.5
prerequisites:
  - A project with PNGs A and B, a triangulated OBJ, a two-mesh GLB and a normal map.
---

## Step: Reload cached images

**Action:** Enable *Cache Resources* on [ui:LoadImage]. Edit A, switch to B, edit A again, then return to A. Load and repair a corrupt project PNG. Repeat with a linked or external PNG, then reevaluate without changing *Path*.

**Expected:** A refreshes on save and on return. B stays visible while selected. Switching from A to a corrupt PNG keeps A visible and reports an error. Both repaired images appear and their errors clear.

## Step: Rename and repair an OBJ

**Action:** In [ui:LoadObjEdges], load `Project:models\a.obj`. Rename it, corrupt it, repair it with a moved vertex, then clear *Path*.

**Expected:** *Path* follows the rename. Edges survive failure, update on repair and disappear when cleared.

## Step: Reload glTF buffers

**Action:** Render [ui:LoadGltf] with a normal map. Switch *Child Index*, corrupt the GLB, then save valid edits repeatedly.

**Expected:** Switching changes the mesh. Failure preserves it. Valid saves clear the error. Shading stays smooth and GPU memory stays stable.

## Step: Refresh external and linked meshes

**Action:** Edit both meshes and reevaluate. Relink, then recreate the same link to a different folder. Load a locked OBJ, unlock it and reevaluate after one second.

**Expected:** Edits appear without reselection. Existing and new loaders use the current folder. The unlocked OBJ loads without another save.
