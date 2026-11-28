---
id: source-extensions
title: Source Extensions
scope: extensions
tags: [extensions]
added: 2026-11-28
added-in-version: 4.4
prerequisites:
  - A clone of tixl3d/tixl-examples-by-users (the CommunityExamples project), added to TiXL's project folders.
---

A source extension is an operator project shared with Share Project. TiXL compiles it with its built-in compiler when
the extension is installed and again whenever the editor assemblies it uses change, so it isn't tied to the TiXL
version it was packed with. Installed extensions are read-only.

## Step: Packing a project with Share Project

**Action:**
In the project list, open the context menu of CommunityExamples and choose Share Project. Export the package into an empty folder.

**Expected:**
- The folder holds `Examples.Community.1.0.0.nupkg` (about 19 MB).
- Opened as a zip, it contains the `.csproj`, `Symbols/`, `Assets/` and `Utils/HitFilmComposite.cs`, but no `.temp/`, `bin/` or `obj/` folder.

## Step: Removing the project before installing it as an extension

**Action:**
Remove CommunityExamples from TiXL's project folders and close TiXL.

**Expected:**
- The project no longer appears in the project list after the next start. (An extension whose package is already loaded as a project is skipped.)

## Step: Installing from a file

**Action:**
Start TiXL and open Settings → Extensions. Click Install from File..., pick the exported package, then click Restart to Apply.

**Expected:**
- Before the restart the row reads "Will be installed on restart".
- After the restart the log shows "Compiled extension Examples.Community in …ms" followed by "Loaded extension Examples.Community", and no errors.
- The row reads "Installed".

## Step: Using the extension's operators

**Action:**
In the symbol library, search for `CelShadingExample` and open it, then do the same for `ImageMosaicExample` and `LoadHFCSExample`.

**Expected:**
- All three render: the cel-shaded statue (a mesh from the extension's assets), a grid of frog photos (the extension's own C# operators) and an orange "TEST" composition (helper code from `Utils/`).
- The operators are shown as read-only; changing a parameter isn't saved into the extension folder.

## Step: Starting again without compiling

**Action:**
Restart TiXL without changing anything.

**Expected:**
- The log shows "Loaded extension Examples.Community" with no "Compiled extension" line before it.

## Step: A source extension that no longer compiles

**Action:**
Close TiXL. In `<settings>/Extensions/Examples.Community/`, add the line `this is not C#` to the end of any `.cs` file in `Symbols/`, and delete `.temp/build/editor-fingerprint.txt`. Start TiXL and open Settings → Extensions.

**Expected:**
- TiXL starts normally and all other projects load.
- The log warns "Skipping extension Examples.Community: it doesn't compile with this version of TiXL." with the first compiler errors.
- The row reads "Installed · doesn't work with this TiXL version, needs an update".
- Unchecking the row and restarting removes the extension.
