# PairPointsForLines

*in [Lib.point.combine](README.md)*

Combines two point buffers into pairs, separated by separators, so they can be drawn as connection lines between the points.

The point counts may differ: the shorter buffer is repeated.

See also: [PairPointsForSplines], [PairPointsForGridWalkLines]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **GPoints** (BufferWithViews Required) | — |
| **GTargets** (BufferWithViews Required) | — |
| **SetWTo01** (Boolean) | Sets F1 to 0 for the points of GPoints and to 1 for those of GTargets. |

## Outputs
| Name | Type |
|---|---|
| **OutBuffer** | T3.Core.DataTypes.BufferWithViews |

