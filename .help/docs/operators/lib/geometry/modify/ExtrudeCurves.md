# ExtrudeCurves

*in [Lib.geometry.modify](README.md)*

Fills closed curves into solid geometry and optionally extrudes them with a bevel - the way from [StringToCurves] to solid 3D text. The result is CPU geometry, so put [GeometryToMesh] after it to draw it.

Depth 0 gives a flat fill; with Depth, front and back caps are joined by walls, and Bevel rounds (or with BevelSegments 1 chamfers) the edges. Overlapping and nested contours are resolved by the fill rule (non-zero by default, EvenOdd as option), so variable-font overlaps disappear. One part per input part (glyph), with the input's part attributes carried over for [ColorFacesFromAttribute] and [GeometryToMeshChunks]; the primitive attribute IsSide marks walls and bevels. Point attributes of the curves (a selection, colors, your own) carry over too: outline points take the value at their place on the curve, lattice points inside the caps blend between the outlines to their left and right, so a selection made on the curves can bend the extruded letters with [TransformGeometry]. Walls get their curve's primitive attributes. KeepCurves leaves the source curves in each part. Walls and bevels are smooth shaded along round outlines and hard at corners sharper than SmoothAngle; FlatShading makes every wall and bevel facet flat. Weight offsets the outline outwards (negative: inwards) for a faux bold or light look; it thickens stems and shrinks counters, so it stays convincing only for small amounts. Tolerance is the flattening precision. Keep Bevel below half of the thinnest stroke: a larger bevel folds the inset outline over itself and opens the surface.

AKA: CurvesToGeometry, extrude text, 3d text, fill curves, tessellate, curves to mesh

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Curves** (Geometry Required) | — |
| **Depth** (Single) | Extrusion depth. 0 gives a flat fill. |
| **DepthAttribute** (String) | Optional float attribute that scales Depth per part, e.g. Depth written per letter by [CustomGeometryAttribute] for a depth wave across a text. A primitive or point attribute uses the part's largest value; a missing one leaves Depth as it is. |
| **Bevel** (Single) | Size of the bevel at the front and back edges. Keep it below half of the thinnest stroke. |
| **BevelSegments** (Int32) | Number of bevel segments, clamped to 1..16. 1 gives a chamfer. |
| **Weight** (Single) | Offsets the outline outwards (positive) or inwards (negative) for a bolder or lighter look. |
| **FlatShading** (Boolean) | Uses flat normals for all walls and bevels. |
| **SmoothAngle** (Single) | Corners sharper than this angle (degrees) are shaded hard. |
| **Tolerance** (Single) | Maximum deviation when flattening the curves into polygons. Smaller values give smoother outlines and more faces. |
| **Front** (Boolean) | Generates the front cap. |
| **Back** (Boolean) | Generates the back cap. |
| **Sides** (Boolean) | Generates the walls and bevels. Only used with Depth > 0. |
| **EvenOdd** (Boolean) | Uses the even-odd fill rule instead of non-zero. |
| **KeepCurves** (Boolean) | Keeps the source curves in each part, after its polygons, as a sketch stays beside the body it was extruded from. |
| **Lattice** (Single) | Cell size of a grid that splits the flat caps into regular quads (0: off), so [SubdivideGeometry] and deformers don't produce long thin triangles. Where the outline crosses a grid line it gets a point, unless a corner is within a tenth of a cell. Not combined with a bevel. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Geometry |

