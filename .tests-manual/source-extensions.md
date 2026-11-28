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

## Step: Listing extensions from a registry

**Action:**
Close TiXL and uninstall Examples.Community (untick it in Settings → Extensions and restart first). Put the package from the Share Project step into a folder next to a `registry.json` like this, with the package's size and SHA-256 filled in:
`{ "formatVersion": 1, "extensions": [ { "id": "Examples.Community", "title": "Community Examples", "author": "tixl3d", "licence": "MIT", "versions": [ { "version": "1.0.0", "minTixlVersion": "4.4", "url": "Examples.Community.1.0.0.nupkg", "size": <bytes>, "sha256": "<sha256>" } ] } ] }`
Start TiXL with the environment variable `TIXL_EXTENSIONS_REGISTRY` set to that folder and open Settings → Extensions.

**Expected:**
- Community Examples is listed with `1.0.0 · MIT · <size>` and "By tixl3d, not maintained by the TiXL team."
- Ticking it and clicking Install & Restart installs it; the log shows the compile and "Loaded extension Examples.Community".

## Step: A registry that can't be reached

**Action:**
Close TiXL, rename the registry folder, and start TiXL again with the same environment variable. Open Settings → Extensions.

**Expected:**
- The list still shows Community Examples, with the note "Offline: showing the community extensions from <date>."
- Nothing else warns or fails.

