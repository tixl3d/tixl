---
id: package-properties
title: Package properties and dependencies
scope: project-structure
tags: [projects, extensions, share]
added: 2026-12-05
added-in-version: 4.4
prerequisites:
  - A writable user project `DepTest` whose graph uses at least one operator from another loaded, non-built-in package (for example an installed extension or a second user project).
  - A text editor to look at `DepTest.csproj`.
related-help:
  - ../.help/docs/using/Extensions.md
  - ../.help/references/topics/ui/PackageProperties.md
---

Verifies the Package Properties dialog, the dependency checks it enables and how Share Project uses them.

## Step: Open the dialog

**Action:**
In the Hub's project list, right-click `DepTest` and choose **Package Properties...**.

**Expected:**
- The dialog shows `Title`, `Description`, `Licence`, `Extension Id` and the read-only `Version`, filled from `DepTest.csproj`.
- Under **Dependencies** it says *None. Lib and Types are always available.*
- Below that, the package you use is listed with a warning icon as *<Title>: N operators used, not declared* and a **+** button.

## Step: Declare the dependency

**Action:**
Click **+** next to the undeclared package, then **Apply**. Open `DepTest.csproj` in the text editor.

**Expected:**
- The row moved into the dependency list with a checkmark and *<id>  <version> or newer*.
- The `OperatorPackages` item group contains one `<Operators Include="<id>" Version="<version>" ResourcesOnly="False" />`.
- No recompile was triggered (no compile messages in the console).

## Step: Edit metadata

**Action:**
Open the dialog again, set `Title` to `Dependency Test`, `Licence` to `CC-BY-4.0` (pick it from the suggestions), `Extension Id` to `me.DepTest`, apply. Then enter `not an id` as Extension Id.

**Expected:**
- The csproj now has `<Title>`, `<PackageLicenseExpression>` and `<TixlExtensionId>` with these values.
- With `not an id`, a warning *Use <owner>.<Name>* appears and **Apply** is disabled. Cancel.
- Clearing a field and applying removes the property from the csproj.

## Step: Missing and outdated dependencies

**Action:**
In the dialog, use **Add dependency...** to add any other package, apply and close. Edit `DepTest.csproj` by hand: change that entry's `Version` to `99.0.0`, and add `<Operators Include="nobody.Missing" Version="1.0.0" ResourcesOnly="False" />`. Restart TiXL.

**Expected:**
- Under `DepTest` in the project list: *2 dependencies missing or outdated* in the attention colour; hovering lists both ids.
- Opening `DepTest` logs one warning for the outdated and one for the missing dependency.
- In **Package Properties...** the outdated row says *99.0.0 needed, <x> loaded*, the missing one *nobody.Missing 1.0.0 is not loaded*. The trash icon removes a row; **Apply** saves the change and the project list line disappears once nothing is wrong.

## Step: Share Project with another user project

**Action:**
Use an operator from a second user project inside `DepTest` (not an installed extension). Remove that project from the dependencies if it is listed. Right-click `DepTest` → **Share Project...**.

**Expected:**
- The export is blocked: *Declare the projects this one uses before sharing it:* with one line per project and an operator count.
- **Package Properties...** opens the dialog; adding the project there and applying, then opening **Share Project...** again, enables **Export**. The exported `.nupkg`'s `.nuspec` lists the project's extension id under `<dependencies>`.
