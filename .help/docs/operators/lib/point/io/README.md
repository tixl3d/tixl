# Lib.point.io

## Operators

- [**DataPointConverter**](DataPointConverter.md) — Converts point data from CSV or JSON files into a GPU structured buffer of Point objects. It supports custom column mapping for CSV files and can export the converted points back to CSV or JSON.
- [**DataPointImportExport**](DataPointImportExport.md) — Imports a JSON point list into a GPU structured buffer and optionally exports it again. The node keeps the imported data in an internal buffer, so the points remain visible even when the import trigger is released. It also features an autoload capability that re-imports the file when the ImportFilePath is modified.
- [**LineTextPoints**](LineTextPoints.md) — Loads a single line SVG font and generates a point buffer for a text. This can then be rendered as lines, particle effects, or mesh.
- [**LoadSvg**](LoadSvg.md) — Loads an SVG file as a list of points so it can be rendered as points or lines.
- [**PrepareSvgLineTransition**](PrepareSvgLineTransition.md) — Writes a normalized progress offset into the F1 attribute of each line point so that line strokes (e.g. from [LoadSvg]) can be drawn in sequence.

---

*Auto-generated from the operator library.*
