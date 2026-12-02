# SamplePointsByCameraDistance

*in [Lib.point.modify](README.md)*

Multiplies the F1 attribute of points by a curve value that depends on their distance to the active camera.

For example, to make distant points appear larger or smaller than nearby points. Needs a point source such as [GridPoints], [RadialPoints] or [SpherePoints] and [DrawPoints], [DrawLines] or similar to view the result.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Points** (BufferWithViews) | — |
| **NearRange** (Single) | Camera distance mapped to the start of the curve. |
| **FarRange** (Single) | Camera distance mapped to the end of the curve. |
| **WForDistance** (Curve) | Curve mapping the normalized distance (0 at NearRange, 1 at FarRange) to a factor for F1. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.BufferWithViews |

