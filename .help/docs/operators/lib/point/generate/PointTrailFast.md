# PointTrailFast

*in [Lib.point.generate](README.md)*

Keeps previous copies of points in a cycling buffer that can be used to draw trails and other effects.

This is faster than [PointTrail] because the buffer is not reordered: each frame only the newest copy is written and the following slot is turned into a separator. Use [PointTrail] if the points need to be ordered or the trail position is needed as an attribute.

Use with [DrawLines], [DrawPoints], [DrawBillboards] or similar.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **GPoints** (BufferWithViews Required) | — |
| **TrailLength** (Int32) | Number of copies kept for each point. |
| **IsEnabled** (Boolean) | — |
| **Reset** (Boolean) | — |
| **AddSeperatorThreshold** (Single) | If larger than 0, inserts a separator when a point moved further than this distance since the last frame. Helpful to avoid lines when points wrap around or respawn. |

## Outputs
| Name | Type |
|---|---|
| **OutBuffer** | T3.Core.DataTypes.BufferWithViews |

