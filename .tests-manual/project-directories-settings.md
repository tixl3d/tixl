---
id: project-directories-settings
title: Project Directories Setting
scope: settings
tags: [user, settings]
added: 2026-07-29
added-in-version: 4.2
prerequisites:
  - None.
---

The **Project Directories** list in the Settings window defines which top-level
folders are scanned for projects. This checks that edits are saved immediately,
that the shared restart button in the Settings sidebar appears after a change and
collects other settings that need a restart, and that the warning tooltip for
missing folders renders correctly.

## Step: Warning tooltip reads normally

**Action:**
Open **Settings → Projects**. Add a directory path that does not exist (e.g.
`C:\DoesNotExist`) to **Project Directories**, then hover the warning icon next
to the entry.

**Expected:**
- A tooltip reads "Folder does not exist" as a normal horizontal line of text —
  not one character per line in a narrow vertical strip.

## Step: Restart button appears after a change

**Action:**
Add or remove an entry in the **Project Directories** list.

**Expected:**
- A **Restart** button appears at the bottom of the Settings sidebar, above the folder icon.
- No restart button appears next to the list itself.
- Hovering it shows a tooltip that lists "Project Directories".

## Step: Restart button collects other settings

**Action:**
Open **Settings → Rendering** and change **Frame Latency**, then hover the **Restart** button again.

**Expected:**
- The button stays in the sidebar on every category.
- The tooltip lists "Project Directories, Frame Latency".

## Step: Changes persist and restart applies them

**Action:**
Set **Frame Latency** back to its previous value. Add a real folder containing TiXL projects to the list, make
an unsaved change in an open project, then click **Restart** in the sidebar.

**Expected:**
- The editor closes and a new instance starts on its own.
- The unsaved project change is still there after the restart.
- After the restart, **Settings → Projects** still lists the added folder, and its
  projects show up in the project hub.

## Step: Remove the test entries

**Action:**
Remove the entries added above, then restart via the button again.

**Expected:**
- The list is back to its previous state after the restart.
