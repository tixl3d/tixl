---
id: point-data-converter
title: Point Data Converter
scope: graph-window
tags: [smoke, user, point-buffer, csv]
added: 2026-12-03
added-in-version: 4.5
prerequisites:
    - A project with an empty graph is open.
    - A CSV in the project's assets contains Position X, Position Y and Red columns with distinct nonzero values.
---

## Step: Picking and remapping columns

**Action:**
Add `DataPointConverter`, pick the CSV with `FilePath` and connect `PointBuffer` to `DrawPoints`. Open the `PositionX` dropdown, choose `Position Y`, then `(none)`.

**Expected:**

- The status shows the loaded point count. The dropdown lists `(none)` and the CSV headers.
- X follows Y, then becomes zero, without pressing `Convert`.

## Step: Reloading a project asset

**Action:**
Restore `Position X`. Edit a position in the CSV and save it. Leave a quoted field unclosed and save again, then fix it and click `Convert`.

**Expected:**

- Saving the project asset updates the points without clicking `Convert`.
- The malformed file shows an error and clears the points. Fixing it restores the points and clears the error.

## Step: Exporting

**Action:**
Trigger `Export` with an empty `ExportFilePath`, then pick a writable JSON destination and try again. Export a player with only this operator referencing the CSV.

**Expected:**

- The operator reports the export failure without losing the loaded points, then reports success.
- The player includes the source CSV and renders the points without the original project folder.
