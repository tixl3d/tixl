---
id: extensions-in-source-builds
title: Extensions in Source Builds
scope: extensions
tags: [extensions, developer]
added: 2026-12-05
added-in-version: 4.4
prerequisites:
  - A Debug build of TiXL from source, started without the TIXL_DEBUG_EXTENSIONS environment variable.
  - A project that uses an NDI operator, such as [NdiOutput].
---

In a build from source, the checkboxes in Settings → Extensions pick which optional packages under `Operators/` are
built from source. Nothing is downloaded or installed for them. `TIXL_DEBUG_EXTENSIONS` overrides the choice.

## Step: Source packages are listed

**Action:**
Open Settings → Extensions.

**Expected:**
- Ableton Link, Community Examples, MediaPipe and NDI show "built from source" in their details and "Not loaded in this source build", with an empty checkbox that can be clicked. Rows that were ticked in an earlier run show "Built from source in this TiXL build" instead.
- Optional packages that aren't in the published list appear with their folder name and "Not in the list of published extensions yet."
- Extensions loaded from your projects still show a ticked checkbox that can't be clicked.

## Step: Switching an extension on

**Action:**
Tick NDI. Check the button below the list, then click Install & Restart.

**Expected:**
- Ticking NDI enables the Install & Restart button; unticking it again disables the button.
- No download message appears, and TiXL restarts straight away.
- After the restart, the log has no "Not loading optional packages" line naming Ndi, and the project that uses NDI shows its operator without a missing-operator marker.
- The NDI row reads "Built from source in this TiXL build", with a ticked checkbox.
- `<settings>/Extensions/source-build.json` contains `["Ndi"]`.

## Step: Switching it off again

**Action:**
Untick NDI and click Install & Restart.

**Expected:**
- After the restart, the log line "Not loading optional packages" names Ndi again.
- The project that uses NDI still opens; its NDI operator shows as missing and is kept when the project is saved.

## Step: The environment variable overrides the choice

**Action:**
Close TiXL and start it with `TIXL_DEBUG_EXTENSIONS=AbletonLink`. Open Settings → Extensions.

**Expected:**
- Ableton Link reads "Built from source · picked by TIXL_DEBUG_EXTENSIONS" and the other source packages read "Not loaded · picked by TIXL_DEBUG_EXTENSIONS".
- None of their checkboxes can be clicked.
- `source-build.json` is unchanged.

## Step: Release builds are unaffected

**Action:**
Start a Release build and open Settings → Extensions.

**Expected:**
- No row says "built from source"; Ableton Link, Community Examples, MediaPipe and NDI are offered for download as before.
