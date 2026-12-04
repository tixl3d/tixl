# MergeCurves

*in [Lib.geometry.modify](README.md)*

Merges overlapping closed curves into clean outlines, e.g. letters whose strokes cross or the dot of an i that overlaps the T next to it.

Union removes the segments inside other shapes, Xor turns overlaps into holes and Intersect keeps only the overlaps. The curves are merged flat in the XY plane after flattening, so the result consists of straight segments. Letters that don't touch stay separate parts, with all their pieces (the dot of an i); touching ones become one part with the pivot and attributes of the first of them. Open curves and polygons pass through.

AKA: boolean, union, unite, combine shapes, remove overlap, pathfinder

Tips
- [StringToCurves] -> MergeCurves -> [ExtrudeCurves] avoids walls inside overlapping strokes.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Curves** (Geometry Required) | — |
| **Mode** (Int32) | Union removes the segments inside other shapes, Xor turns overlapping areas into holes, Intersect keeps only the areas where shapes overlap. |
| **Tolerance** (Single) | Maximum deviation when flattening the curves before merging. Smaller values keep round shapes rounder; the result consists of straight segments. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Geometry |

