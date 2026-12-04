# SetAttributesWithPointFields

*in [Lib.point.modify](README.md)*

Modifies point attributes like position, orientation, color and W depending on their distance to a second, small set of field points.

Only the first 10 field points are used.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Amount** (Single) | — |
| **Range** (Single) | — |
| **OffsetRange** (Single) | — |
| **GainAndBias** (Vector2) | — |
| **Variation** (Single) | — |
| **AffectColor** (Single) | — |
| **ColorMode** (Int32) | — |
| **Gradient** (Gradient) | — |
| **AffectPosition** (Single) | — |
| **AffectOrientation** (Single) | — |
| **OrientationUpVector** (Vector3) | — |
| **AffectW** (Single) | — |
| **WMode** (Int32) | — |
| **WCurveAffectsWeight** (Boolean) | — |
| **WCurve** (Curve) | — |
| **Points** (BufferWithViews Required) | — |
| **FieldPoints** (BufferWithViews Required) | Controls the modification field. Note that count is clamped to 10. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.BufferWithViews |

