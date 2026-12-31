---
id: change-username
title: Change Username
scope: settings
tags: [projects, settings]
added: 2026-12-31
added-in-version: 4.5
prerequisites:
  - TiXL runs with an empty settings folder, or the username was changed to `test_a` before any project was created.
related-help:
  - ../.help/docs/getting-started/Introduction.md
---

Covers usernames with an underscore, and moving existing projects to a new username. The username is the first part
of every project's namespace.

## Step: Duplicating with an underscore in the username

**Action:**
With the username `test_a`, create the projects `Alpha` and `Beta`. Open `Alpha`, add a [Blob], select it and choose
**Symbol → Duplicate as new type**. Pick `Alpha` as the project and enter a name.

**Expected:**
- The namespace `test_a.Alpha` is accepted without a warning.
- **Duplicate** is enabled and creates the operator.

## Step: Rejecting invalid usernames

**Action:**
Open **Settings → Projects** and type in turn: `1a`, `a b`, `item`, `float`.

**Expected:**
- Each one shows a warning, and no **Change Username...** button appears.

## Step: Cancelling

**Action:**
Type `new_b`, click **Change Username...** and then **Cancel**.

**Expected:**
- Before clicking, the button appears below the field. The username isn't changed while typing.
- The dialog shows both names and offers to rename 2 projects; the tooltip lists their namespaces.
- After cancelling, new projects still use `test_a`.

## Step: Renaming the projects

**Action:**
In `Beta`, use an image from the assets of `Alpha` in a [LoadImage]. Then change the username to `new_b` with the
checkbox on, and click **Change and Restart**.

**Expected:**
- TiXL restarts on its own.
- The Projects panel lists `new_b.Alpha` and `new_b.Beta`. Folder and project names are unchanged.
- The duplicated operator still works, and `Beta` still shows the image.
- `Restore from Backup` of both projects offers an entry marked "kept".

## Step: Keeping the projects

**Action:**
Change the username to `test_c` with the checkbox off.

**Expected:**
- TiXL restarts. `new_b.Alpha` and `new_b.Beta` keep their namespaces and still open.
- `Add Project...` suggests a namespace starting with `test_c`.
