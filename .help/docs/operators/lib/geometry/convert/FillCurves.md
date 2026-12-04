# FillCurves

*in [Lib.geometry.convert](README.md)*

Fills the closed curves of a geometry with flat polygons, holes included, for example to turn [StringToCurves] into flat letters.

The result is a regular polygon geometry: it can be subdivided, displaced, transformed or colored before [GeometryToMesh] draws it. To only render flat shapes, connect the curves to [GeometryToMesh] directly; it fills closed curves itself. For depth, walls and bevels use [ExtrudeCurves].

Inset adds a ring of quads along the outline with a smaller cap inside, so the boundary has an edge loop to hold when subdividing or deforming. The ring faces are tagged with the `IsInset` primitive attribute (1), the cap with 0, so [ColorFacesFromAttribute] can tint them.

Point attributes of the curves carry over: outline points take the value at their place on the curve, lattice points blend between the outlines to their left and right. Part attributes are kept.

AKA: fill, polyfill, triangulate curves, flat text, cap

Tips
- [StringToCurves] -> FillCurves -> [SubdivideGeometry] (Smoothness 0) -> [DisplaceGeometry] gives letters with enough points to deform.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Curves** (Geometry Required) | — |
| **Tolerance** (Single) | Maximum deviation when flattening the curves into polygons. Smaller values give smoother outlines and more faces. |
| **Weight** (Single) | Offsets the outline outwards (positive) or inwards (negative) for a bolder or lighter look. |
| **Inset** (Single) | Width of a ring of quads along the outline, with the cap filled inside it (0: off). The boundary gets an edge loop to hold when subdividing or deforming. Limited so thin stems keep a cap between their sides. |
| **EvenOdd** (Boolean) | Uses the even-odd fill rule instead of non-zero. |
| **KeepCurves** (Boolean) | Keeps the source curves in each part, after its polygons, e.g. to draw an outline over the fill. |
| **Lattice** (Single) | Cell size of a grid that splits the flat caps into regular quads (0: off), so [SubdivideGeometry] and deformers don't produce long thin triangles. Where the outline crosses a grid line it gets a point, unless a corner is within a tenth of a cell. With Inset, the cap's border cells snap to the nearest inset point instead, so the inset ring keeps its quads. With ConstrainedDelaunay, the grid points become vertices of the Delaunay triangulation instead. Not combined with a bevel. |
| **ConstrainedDelaunay** (Boolean) | Triangulates the caps with a constrained Delaunay triangulation instead of the default fill. Its triangles have better shapes, avoiding the long thin ones that fold when the cap is subdivided or deformed. With Lattice, the lattice's grid points become additional interior vertices, so the cap keeps its point density. Falls back to a regular cap and warns where the outlines can't be constrained, such as self-intersecting inset rings. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Geometry |

