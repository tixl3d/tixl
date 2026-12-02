# BevelGeometry

*in [Lib.geometry.modify](README.md)*

Bevels the edges of a geometry: faces are inset, edges become rounded profile strips, vertices become corner patches.

Edges between faces that meet at less than FlatAngle are skipped: those faces are merged into one polygon first and points on straight edges are dropped, which keeps the polygon count low on fractured or triangulated input without changing its look. Method decides how short edges and thin faces limit the width. Works on polygons; curve primitives pass through unchanged and come after all parts.

AKA: chamfer, round edges, fillet

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Geometry** (Geometry Required) | — |
| **Width** (Single) | Bevel width in world units. Narrowed locally where edges are short or faces are thin, see Method. |
| **Method** (Int32) | Fast limits the width per point: a corner uses at most about half of each adjacent edge, so a short edge only narrows the bevel around it. Straight Skeleton shrinks each face and removes edges that shrink to nothing, so the bevel keeps its full width past short edges; slower, and concave faces stop short where a corner would split them. |
| **FlatAngle** (Single) | Faces meeting at less than this angle (degrees) are merged and their shared edge gets no bevel. 0 bevels every edge. |
| **Segments** (Int32) | Number of segments of the bevel profile, clamped to 1..16. |
| **Roundness** (Single) | Blends the profile between a straight chamfer (0) and a circular arc (1). |
| **FlatShading** (Boolean) | Uses flat normals for every bevel facet. |
| **RoundCorners** (Boolean) | Builds rounded patches at the vertices instead of flat fans. Needs more than one segment. |
| **Async** (Boolean) | Computes the result on a background thread. The previous result stays visible until the new one is ready. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Geometry |
| **HasChanged** | System.Boolean |

