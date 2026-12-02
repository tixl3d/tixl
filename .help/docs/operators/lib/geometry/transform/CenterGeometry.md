# CenterGeometry

*in [Lib.geometry.transform](README.md)*

Moves geometry so a normalized pivot inside its bounding box lands on the world origin.

Pivot (0,0,0) centers the bounding box; (0,-0.5,0) puts the bottom center on the ground plane. Useful for imported OBJ files that aren't centered.

AKA: align, origin, normalize position

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Geometry** (Geometry Required) | — |
| **Pivot** (Vector3) | Point of the bounding box moved to the origin, in -0.5..0.5 per axis. (0,0,0) is the center. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Geometry |

