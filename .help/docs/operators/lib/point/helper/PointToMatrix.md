# PointToMatrix

*in [Lib.point.helper](README.md)*

Converts the first point of a CPU point list into a 4x4 transformation matrix.

The matrix combines the position, orientation and scale of the point.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **CamPointBuffer** (StructuredList) | — |
| **SamplePos** (Single) | — |
| **FieldOfView** (Single) | — |
| **Roll** (Single) | — |
| **PositionOffset** (Vector3) | — |
| **AlsoOffsetTarget** (Boolean) | — |
| **RotationOffset** (Vector3) | — |
| **LensShift** (Vector2) | — |
| **ClipPlanes** (Vector2) | — |
| **AspectRatio** (Single) | — |
| **Up** (Vector3) | — |

## Outputs
| Name | Type |
|---|---|
| **Matrix** | System.Numerics.Vector4[] |

