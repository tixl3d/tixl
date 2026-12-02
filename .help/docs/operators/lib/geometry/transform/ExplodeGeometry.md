# ExplodeGeometry

*in [Lib.geometry.transform](README.md)*

Separates the parts of a geometry visually.

Each part shrinks toward its pivot by Shrink and moves outward from the geometry center by Distance. Combine with [VoronoiFracture] to reveal the fracture cells. Points shared between parts move with the last part touching them. AutoCenter explodes from the mean part pivot - which shifts when parts are filtered upstream; disable it and set Center to keep the remaining parts in place.

AKA: separate parts, spread

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Geometry** (Geometry Required) | — |
| **Distance** (Single) | Distance in world units that each part moves away from the center. |
| **Shrink** (Single) | Scales each part towards its pivot. 0 keeps the size, 1 shrinks it to a point. |
| **AutoCenter** (Boolean) | Uses the mean of all part pivots as center. |
| **Center** (Vector3) | Center to explode from. Only used if AutoCenter is off. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Geometry |

