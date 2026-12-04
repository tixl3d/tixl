# ScatterPointsInVolume

*in [Lib.geometry.generate](README.md)*

Scatters points deterministically inside a box volume or a geometry.

With a Geometry connected, points are placed inside the mesh; otherwise inside the Center/Size box. An optional Density field modulates the distribution via rejection sampling (values clamped to 0..1). The same Seed always produces the same points.

AKA: random points, poisson, volume scatter

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Geometry** (Geometry) | Optional closed mesh. If connected, points are placed inside it and Center/Size are ignored. |
| **Count** (Int32) | Number of points, clamped to 0..1,000,000. |
| **Center** (Vector3) | Center of the box. Only used without Geometry. |
| **Size** (Vector3) | Size of the box. Only used without Geometry. |
| **Density** (ScalarField) | Optional field that modulates the probability of a point. Values are clamped to 0..1. |
| **Seed** (Int32) | — |

## Outputs
| Name | Type |
|---|---|
| **ResultList** | T3.Core.DataTypes.StructuredList |

