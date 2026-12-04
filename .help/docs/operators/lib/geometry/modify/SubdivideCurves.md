# SubdivideCurves

*in [Lib.geometry.modify](README.md)*

Splits long curve segments into shorter ones while keeping short segments intact.

The curve shape is preserved exactly; only the number of segments changes. This is useful after [StringToCurves] to get evenly dense outlines for deformation or point distribution.

Points are numbered along each curve, so index-based selections step along the outline. Point attributes are interpolated onto new points; polygons pass through unchanged.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Curves** (Geometry) | — |
| **MaxEdgeLength** (Single) | Segments longer than this are split. |
| **EvenSpacing** (Boolean) | Splits segments into parts of equal arc length instead of equal curve parameter. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Geometry |

