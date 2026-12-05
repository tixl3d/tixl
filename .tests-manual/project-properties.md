---
id: project-properties
title: Project properties and dependencies
scope: project-structure
tags: [projects, extensions, share]
added: 2026-12-05
added-in-version: 4.4
prerequisites:
  - A writable user project `DepTest` whose graph uses at least one operator from an optional extension (e.g. Community Examples) or a second user project.
  - A text editor to look at `DepTest.csproj`.
related-help:
  - ../.help/docs/using/Extensions.md
  - ../.help/references/topics/ui/ProjectProperties.md
---

Verifies the Project Properties dialog, the dependency checks it enables and how Share Project uses them.

## Step: Open the dialog

**Action:**
In the Hub's project list, right-click `DepTest` and choose **Properties...** (under the *Project* header).

**Expected:**
- The dialog shows `Title`, `Description`, `Licence`, `Extension Id` and the read-only `Version`, filled from `DepTest.csproj`.
- Below them, a **Dependencies** list spans the full dialog width, with an **Add...** button at its right end.
- The list says *None. Everything that ships with TiXL is always available.* Examples, Io or Video never show up.
- Under *Used but not declared*, the extension or project you use is a row with a warning icon, its title, *N symbols used* (distinct symbols, not instances) and a **+** at the right end. Icon, title and detail sit vertically centered on the row.

## Step: Declare the dependency

**Action:**
Click **+** on the undeclared row, then **Apply**. Open `DepTest.csproj` in the text editor.

**Expected:**
- The row moved into the dependency list with a checkmark and *<version> or newer*; hovering it shows the id and folder.
- The `OperatorPackages` item group contains one `<Operators Include="<id>" Version="<version>" ResourcesOnly="False" />`.
- No recompile was triggered (no compile messages in the console).

## Step: Edit metadata

**Action:**
Open the dialog again, set `Title` to `Dependency Test`, `Licence` to `CC-BY-4.0` (pick it from the suggestions), `Extension Id` to `me.DepTest`, apply. Then enter `not an id` as Extension Id.

**Expected:**
- The project list shows `Dependency Test` as the project's name; the namespace line below is unchanged.
- The csproj now has `<Title>`, `<PackageLicenseExpression>` and `<TixlExtensionId>` with these values.
- With `not an id`, a warning *Use <owner>.<Name>* appears and **Apply** is disabled. Cancel.
- Clearing a field and applying removes the property from the csproj.

## Step: Missing and outdated dependencies

**Action:**
In the dialog, use **Add...** to declare any other project or extension, apply and close. Edit `DepTest.csproj` by hand: change that entry's `Version` to `99.0.0`, and add `<Operators Include="nobody.Missing" Version="1.0.0" ResourcesOnly="False" />`. Restart TiXL.

**Expected:**
- Under `DepTest` in the project list: *2 dependencies missing or outdated* in the attention colour; hovering lists both ids.
- Opening `DepTest` logs one warning for the outdated and one for the missing dependency.
- In **Properties...** the outdated row says *needs 99.0.0, <x> is loaded*, the missing one *nobody.Missing* with *1.0.0 or newer, not loaded*. The trash icon removes a row; **Apply** saves the change and the project list line disappears once nothing is wrong.

## Step: Share Project with another user project

**Action:**
Use an operator from a second user project inside `DepTest` (not an installed extension). Remove that project from the dependencies if it is listed. Right-click `DepTest` → **Share...**.

**Expected:**
- The export is blocked: *Declare the projects this one uses before sharing it:* with one line per project and a symbol count.
- **Project Properties...** opens the dialog; adding the project there and applying, then opening **Share...** again, enables **Export**. The exported `.nupkg`'s `.nuspec` lists the project's extension id under `<dependencies>`.
