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

**Action:** Enable *Cache Resources* on [ui:LoadImage]. Edit A, switch to B, edit A again, then return to A. Select a corrupt project PNG, edit A again, then repair the PNG.

**Expected:** A refreshes on save and on return. B stays visible while selected. A keeps updating while the error names the corrupt PNG. The repaired image appears and the error clears.

## Step: Rename and repair an OBJ

**Action:** In [ui:LoadObjEdges], load `Project:models\a.obj`. Rename it, corrupt it, repair it with a moved vertex, then clear *Path*.

**Expected:** *Path* follows the rename. Edges survive failure, update on repair and disappear when cleared.

## Step: Reload glTF buffers

**Action:** Render [ui:LoadGltf] with a normal map. Switch *Child Index*, corrupt the GLB, then save valid edits repeatedly.

**Expected:** Switching changes the mesh. Failure preserves it. Valid saves clear the error. Shading stays smooth and GPU memory stays stable.
