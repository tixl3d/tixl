---
id: point-data-converter
title: Point Data Converter
scope: graph-window
tags: [smoke, user, point-buffer, csv]
added: 2026-12-03
added-in-version: 4.4
prerequisites:
  - A project with an empty graph is open.
  - A CSV file with a header row is available.
---

`DataPointConverter` loads a CSV or JSON file and maps its columns into the attributes of a point buffer. This set checks the CSV parsing rules, the column mappings, failure reporting and reload behaviour.

## Step: Adding the operator

**Action:**
Open the symbol browser, search for `DataPointConverter`, and add it to the graph.

**Expected:**
- The operator shows a `PointBuffer` output and inputs for the file, conversion trigger, column mappings and export.
- The parameter panel offers a `Convert` trigger and `FilePath`.

## Step: Loading a CSV

**Action:**
Set `FilePath` to a CSV file with `Position X`, `Position Y` and `Position Z` columns, then trigger `Convert`. Connect `PointBuffer` to a point visualizer such as `DrawPoints`.

**Expected:**
- The status reports the number of loaded points.
- The points appear at the values of the mapped columns.

## Step: Quoted fields and BOM headers

**Action:**
Load a file whose header starts with a UTF-8 byte-order mark and whose first cell is `"Position X"` without quotes, for example:

```csv
Position X,Position Y,Position Z,label
7,2,0,"front, left"
```

**Expected:**
- The `Position X` column is found despite the byte-order mark.
- The quoted cell keeps its comma together.
- The first point is at X=7 and Y=2.

## Step: Picking columns from dropdowns

**Action:**
With the CSV loaded, open the dropdown of a mapping input such as `CsvPosXMapping`.

**Expected:**
- The list starts with `(none)` and then offers the file's header names.
- Selecting a header remaps that attribute immediately, without another `Convert`.
- Selecting `(none)` restores the attribute default.

## Step: Color, F2 and quaternion columns

**Action:**
Load a CSV with `Red`, `Green`, `Blue`, `Alpha`, `F2` and `Rotation W/X/Y/Z` columns, enable `ColorIs0To255`, map the rotation components, then trigger `Convert`.

**Expected:**
- `Color` matches the color columns, with 8-bit values divided by 255.
- `F2` carries the custom attribute value.
- `Orientation` has unit length; zero or non-finite quaternions fall back to identity.

## Step: Rejecting non-finite cells

**Action:**
Replace one mapped value with `NaN`, save the file and trigger `Convert`.

**Expected:**
- The operator reports the loaded point count without NaN positions.
- The affected point uses the attribute default (0 for position, 1 for scale and F1/F2).

## Step: Reporting malformed CSV

**Action:**
Leave a quote unclosed in a data row, save and trigger `Convert`.

**Expected:**
- The operator reports a CSV read error.
- The previous point buffer is cleared instead of showing partially parsed data.

## Step: Reloading

**Action:**
Correct the file, trigger `Convert`, then edit a mapped value and save the file without triggering.

**Expected:**
- The corrected file loads immediately.
- Saving a changed project asset updates the points without another trigger.
