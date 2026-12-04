# CPointToCamera

*in [Lib.point.helper](README.md)*

Creates a camera from the first point of a CPU point list.

The camera is placed at the point position, looks along the point's Z axis and uses its Y axis as up direction. Combine it with [SampleCPoints] to animate a camera along a path.

AKA: CpuPointToCamera

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **CamPointBuffer** (StructuredList) | — |
| **SamplePos** (Single) | — |
| **FieldOfView** (Single) | Vertical field of view in degrees. |
| **Roll** (Single) | — |
| **PositionOffset** (Vector3) | — |
| **AlsoOffsetTarget** (Boolean) | — |
| **RotationOffset** (Vector3) | — |
| **LensShift** (Vector2) | — |
| **ClipPlanes** (Vector2) | Near and far clip distance. |
| **AspectRatio** (Single) | Values below 0.0001 (default -1) use the aspect ratio of the current render resolution. |
| **Up** (Vector3) | — |

## Outputs
| Name | Type |
|---|---|
| **CamReference** | System.Object |

