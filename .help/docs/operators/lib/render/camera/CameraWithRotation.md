# CameraWithRotation

*in [Lib.render.camera](README.md)*

Sets a perspective camera that is oriented by rotation angles or a quaternion instead of a target point.

This is useful when the camera orientation comes from external sources like a tracking system or sensor data. Note that PositionOffset, AlsoOffsetTarget, RotationOffset and Up are only passed to the Reference output and do not affect the rendered view.

See also: [Camera], [OrbitCamera]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Command** (Command Required) | — |
| **Position** (Vector3) | — |
| **RotationMode** (Int32) | Euler: uses Rotation * RotationFactor + RotationOffset2 in degrees.<br/>Quaternion: uses RotationQuaternion (X, Y, Z, W), which should be normalized. |
| **Rotation** (Vector3) | Euler angles in degrees. Note that X rotates around the vertical axis and Y around the horizontal axis. |
| **RotationFactor** (Vector3) | Multiplied with Rotation, e.g. to invert or scale individual axes of sensor data. |
| **RotationOffset2** (Vector3) | Added in degrees after RotationFactor has been applied. |
| **FOV** (Single) | Vertical field of view in degrees. |
| **RotationQuaternion** (Vector4) | Orientation used in Quaternion mode. |
| **PositionOffset** (Vector3) | — |
| **AlsoOffsetTarget** (Boolean) | — |
| **RotationOffset** (Vector3) | — |
| **LensShift** (Vector2) | — |
| **ClipPlanes** (Vector2) | — |
| **AspectRatio** (Single) | For values of 0 or below, the aspect ratio of the current render resolution is used. |
| **Up** (Vector3) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |
| **Reference** | System.Object |

