# SnapPointsToGrid

*in [Lib.point.transform](README.md)*

Moves points towards the center of their grid cell, i.e., snaps them onto a grid.

The Mode and GainAndBias control how points are pulled depending on their distance to the cell center. This can be useful to debug compute shader effects that rely on a spatial grid.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Points** (BufferWithViews Required) | — |
| **Amount** (Single) | — |
| **AmountFactor** (Int32) | — |
| **Mode** (Int32) | — |
| **GridScale** (Single) | — |
| **GridStretch** (Vector3) | — |
| **Offset** (Vector3) | — |
| **Scatter** (Single) | — |
| **GainAndBias** (Vector2) | — |
| **UseWAsWeight** (Boolean) | This is parameter has been deprecated and is only here for reference. |
| **UseSelection** (Boolean) | This is parameter has been deprecated and is only here for reference. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.BufferWithViews |

