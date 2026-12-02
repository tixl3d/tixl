# SubdivideGeometry

*in [Lib.geometry.modify](README.md)*

Splits every polygon of a geometry into quads and optionally smooths it, from linear (Smoothness 0) to Catmull-Clark (1).

Each polygon gets a new point in its center and on each edge. IterationsAttribute and MaxEdgeLength refine only some faces, keeping the surface closed. An attribute can scale the smoothing per point, so only selected regions round off. Attributes like UVs and colors are averaged for the new points, parts keep their polygons and curves pass through unchanged. Where smoothing would turn a face over (long thin faces, e.g. triangulated letter caps), its points keep less smoothing, so the surface never folds.

AKA: subdivision surface, subd, smooth, catmull-clark, tessellate, densify

Tips
- [BevelGeometry] before smoothing keeps edges tighter: a bevelled cube becomes a rounded box.
- Smoothness 0 before [DisplaceGeometry] gives it enough points to move.
- [SelectGeometry] -> SubdivideGeometry with SmoothnessAttribute `Selection` rounds only the selected faces.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Geometry** (Geometry Required) | — |
| **Smoothness** (Single) | Blends the new points from linear (0, the shape is kept, e.g. to add points for [DisplaceGeometry]) to Catmull-Clark (1, a cube becomes a rounded blob). Values beyond 0 to 1 over- or undershoot. |
| **SmoothnessAttribute** (String) | Optional float attribute (any domain) that scales Smoothness per point, e.g. a Selection from [SelectGeometry] to smooth only part of the shape. Empty uses Smoothness everywhere. |
| **MaxEdgeLength** (Single) | When above 0, only faces with an edge longer than this are subdivided, up to Iterations times, so big faces get dense and small ones stay as they are, e.g. before [DisplaceGeometry] on an uneven mesh. 0 subdivides every face. |
| **Iterations** (Int32) | How often to subdivide. Each iteration turns every quad into four; the op stops early before 4 million vertices. |
| **IterationsAttribute** (String) | Optional float attribute that refines faces adaptively: a face is subdivided while its value times Iterations exceeds the iteration, so 1 gets every iteration, 0.5 half of them and 0 none. A Selection from [SelectGeometry] on Primitives refines only the selected faces; a soft or noise-driven value gives gradual density. Neighbouring faces stay closed. |
| **Normals** (Int32) | Auto keeps the input normals interpolated at Smoothness 0 and computes smooth normals otherwise. Interpolate keeps the input's normals, Smooth computes shared point normals (hard above SmoothAngle), Flat leaves the facets visible. |
| **SmoothAngle** (Single) | For smooth normals: edges between faces more than this many degrees apart stay hard, like the corners of a cube next to a rounded region. 180 smooths everything. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Geometry |

