---
id: file-operator-reload
title: File-Backed Operators Reload When the File Changes
scope: graph-window
tags: [user, essential, edge]
added: 2026-12-03
added-in-version: 4.4
prerequisites:
  - An empty project is open in the editor.
  - A file manager (e.g. Windows Explorer) is open.
  - An image editor or any tool that can save a PNG, OBJ, glTF, WAV and MP4 file.
---

Operators that read a file should pick up a new version of that file on their own —
whether it sits in the project's `Assets/` folder or anywhere else on disk. This checks
the reload for the common file types, for files outside the project, and for editors
that save by writing a temporary file and renaming it over the original.

## Step: Rewriting a project image

**Action:**
Create a project asset PNG (e.g. drag any image into the project's Assets window), add a
[ui:LoadImage] operator and point its *Path* at that file. Render it in the output
window. Then overwrite the file with a visibly different image from your image editor.

**Expected:**
- Within about a second, the output shows the new image — no undo, reconnect or restart.
- The operator's status does not report an error.

## Step: Rewriting a file outside the project

**Action:**
Save a PNG somewhere outside the project, e.g. your Desktop. Point a second [ui:LoadImage]
at it, render it, then overwrite that PNG with a different image.

**Expected:**
- The output switches to the new image within about a second.
- The node keeps working after the save; it does not stay stuck on the previous image.

## Step: Saving through a rename

**Action:**
Repeat the external-file step with an editor that writes a temporary file and renames it
over the original (many image editors and exporters do this), or rename the file in the file
manager and then edit it at the new name.

**Expected:**
- The output follows the new contents.
- After renaming, further saves at the new name still reload the output.

## Step: Mesh and scene files

**Action:**
Add a [ui:LoadObj] (and then a [ui:LoadGltf]) operator pointing at a mesh file, render it,
then modify and save the same file on disk (e.g. move a vertex or change the material).

**Expected:**
- The rendered mesh changes to match the saved file within about a second.

## Step: Files that apply to many operators

**Action:**
Point a [ui:LoadSvg], a [ui:ReadFile] and a font-based [ui:Text] at a file, then edit that
file on disk and save it.

**Expected:**
- Each node updates on its own, without touching its parameters.
