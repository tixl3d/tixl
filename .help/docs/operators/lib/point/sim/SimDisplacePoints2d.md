# SimDisplacePoints2d

*in [Lib.point.sim](README.md)*

Displaces points of a simulation buffer by sampling a 2D texture.

This operator modifies the incoming buffer in place, so the displacement accumulates over time when used with [PointSimulation].

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **GPoints** (BufferWithViews Required) | — |
| **DisplaceAmount** (Single) | — |
| **DisplaceOffset** (Single) | — |
| **Twist** (Single) | — |
| **Texture** (Texture2D Required) | — |
| **Center** (Vector3) | — |
| **TextureScale** (Vector2) | — |
| **TextureRotate** (Vector3) | — |
| **TextureMode** (TextureAddressMode) | — |
| **SampleRadius** (Single) | — |

## Outputs
| Name | Type |
|---|---|
| **OutBuffer** | T3.Core.DataTypes.BufferWithViews |

