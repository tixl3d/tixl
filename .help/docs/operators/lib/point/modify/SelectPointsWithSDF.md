# SelectPointsWithSDF

*in [Lib.point.modify](README.md)*

Selects points by writing a value derived from an SDF field into F1 or F2.

Needs an SDF field such as [BoxSDF], [ChainLinkSDF] or [FractalSDF] and points such as [GridPoints], [RadialPoints], [SpherePoints] or [PointsOnMesh].

See also: [SelectPoints], [MoveToSDF]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Points** (BufferWithViews Required) | — |
| **SdfField** (ShaderGraphNode Required) | — |
| **Strength** (Single) | — |
| **StrengthFactor** (Int32) | — |
| **WriteTo** (Int32) | — |
| **Mode** (Int32) | — |
| **Mapping** (Int32) | — |
| **Range** (Single) | — |
| **Offset** (Single) | — |
| **GainAndBias** (Vector2) | — |
| **Scatter** (Single) | — |
| **ClampNegative** (Boolean) | Prevent the result from becoming negative (which could lead to points with inverted scale). |
| **DiscardNonSelected** (Boolean) | Converts points with zero or below selection to Separators (Scale = NaN) so they will not be rendered. |

## Outputs
| Name | Type |
|---|---|
| **Result2** | T3.Core.DataTypes.BufferWithViews |

