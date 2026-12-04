# SpherePoints

*in [Lib.point.generate](README.md)*

Generates evenly distributed points on the surface of a sphere.

Needs [DrawPoints], [DrawLines], [DrawMeshAtPoints] or similar in order to become visible.

See also: [GridPoints], [RadialPoints], [PointsOnMesh]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Count** (Int32) | — |
| **Radius** (Single) | — |
| **Center** (Vector3) | — |
| **StartAngle** (Single) | Rotates the sphere |
| **Scatter** (Single) | Randomly shifts the points on the sphere surface.<br/><br/>Tips:<br/>- Use [RandomizePoints] to move points off the surface. |

## Outputs
| Name | Type |
|---|---|
| **OutBuffer** | T3.Core.DataTypes.BufferWithViews |

