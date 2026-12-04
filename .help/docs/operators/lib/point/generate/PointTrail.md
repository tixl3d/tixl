# PointTrail

*in [Lib.point.generate](README.md)*

Keeps previous copies of points in a cycling buffer and outputs them sorted as trails, e.g. for drawing motion trails.

Compared to [PointTrailFast], the result is reordered every frame so each trail is a continuous line. It can also write the position within the trail into F1, F2 or Scale (e.g. to fade or taper the trail) and add separators between trails.

Use with [DrawLines], [DrawPoints], [DrawBillboards] or similar.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **GPoints** (BufferWithViews Required) | — |
| **TrailLength** (Int32) | Number of copies kept for each point. |
| **WriteTrailOrderTo** (Int32) | Writes the normalized position within the trail (0...1) into the selected attribute. |
| **IsEnabled** (Boolean) | — |
| **Reset** (Boolean) | — |
| **WriteLineSeparators** (Boolean) | Turns the last point of each trail into a separator so trails of different points are not connected when drawn as lines. |

## Outputs
| Name | Type |
|---|---|
| **OutBuffer** | T3.Core.DataTypes.BufferWithViews |

