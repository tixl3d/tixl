# OffsetCurves

*in [Lib.geometry.modify](README.md)*

Grows or shrinks curve outlines by moving every contour sideways by a fixed distance.

A positive Offset expands the filled area of each part (for example a glyph from [StringToCurves]): outlines move outward and holes shrink, whatever winding the source uses. Open contours move to their left. Curved segments stay bezier curves and are split only where needed to stay within Tolerance. Sharp corners stay closed: on the outside they are joined with a miter, a round arc or a bevel, on the inside the two offset edges are trimmed to where they meet. The offset happens in the XY plane. Very large inward offsets can produce self-intersecting loops, which are not removed.

A selection scales the offset per curve, so a [SelectGeometry] upstream can grow only some outlines, or grow them by different amounts.

AKA: inset, outset, grow, shrink, expand, contour offset, parallel curve

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Curves** (Geometry Required) | — |
| **Offset** (Single) | Distance in scene units. Positive values grow shapes, negative values shrink them. |
| **Selection** (String) | Name of a float selection attribute that scales Offset per curve: a curve takes the largest weight of its points, or its primitive or part value, and curves weighted 0 stay unchanged. Empty uses the Selection from an upstream [SelectGeometry] if there is one, and otherwise offsets every curve fully. <All> ignores any selection. |
| **Join** (Int32) | How outer corners are filled: Miter keeps them sharp, Round rounds them with the offset as radius, Bevel cuts them flat. |
| **MiterLimit** (Single) | Longest miter as a multiple of the offset. Sharper corners fall back to a bevel. |
| **Tolerance** (Single) | Maximum deviation of the offset curves from the exact result. Smaller values split curved segments more often. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Geometry |

