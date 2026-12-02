# StraightSkeleton

*in [Lib.geometry.generate](README.md)*

Computes the straight skeleton of the closed curves in a Geometry: every contour edge moves inward at the same speed and the traces of the corners become the skeleton.

The skeleton is the basis for offsetting, insetting, beveling and roof-shaped geometry. Nested contours become holes, every hole can contain another island, and multiple islands are kept as separate parts. Open curves are ignored. The curves are flattened in the XY plane, so a contour's average Z is used as its base height. Contours must be simple and must not touch each other. A contour with nearly degenerate events is retried with a slightly simplified outline, so detailed glyphs still produce a skeleton.

The Skeleton output is the set of inward traces as curves, with Z rising by Height per unit of inward travel. The Roof output is the raised roof surface, one N-gon per contour edge. Both emits the roof polygons and the skeleton curves together: use [GeometryToMesh] or [DrawMesh] for the roof and [DrawCurves] for the skeleton. A float SkeletonTime attribute on the points stores the inward distance.

AKA: straight skeleton, medial axis, roof, offset skeleton

Tips
- Feed [MergeCurves] or [Extrude] outlines with holes into this node.
- Set Height to 0 for a flat skeleton or to 1 for a roof whose slope is 45 degrees.
- The computation grows roughly quadratically with the number of points; keep Async enabled for large text or SVG outlines.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Curves** (Geometry Required) | — |
| **Height** (Single) | Scales inward travel into Z. 0 keeps the result flat, 1 raises the roof at 45 degrees. The SkeletonTime point attribute keeps the unscaled distance. |
| **Tolerance** (Single) | Maximum deviation when flattening curves into straight segments. Smaller values keep round shapes rounder and add more skeleton edges. |
| **Output** (Int32) | Skeleton emits the inward traces as curves, Roof the raised roof faces, Both the roof faces and the skeleton curves. |
| **Async** (Boolean) | Computes the skeleton on a background thread. The previous result stays visible until the new one is ready. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Geometry |
| **HasChanged** | System.Boolean |

