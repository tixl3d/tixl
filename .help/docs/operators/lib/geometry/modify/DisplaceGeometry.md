# DisplaceGeometry

*in [Lib.geometry.modify](README.md)*

Displaces geometry points along their normals by a ScalarField sampled at each point, scaled by Amount.

The Normal attribute is dropped so the displaced surface gets correct faceted normals from [GeometryToMesh].

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Geometry** (Geometry Required) | — |
| **Field** (ScalarField Required) | — |
| **Amount** (Single) | Multiplies the field value. Negative values displace inwards. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Geometry |

