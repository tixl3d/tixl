# TransformFromClipSpace

*in [Lib.point.transform](README.md)*

Transforms point positions and rotations with the camera-to-world matrix of the current camera.

Positions are divided by the resulting w. Useful to attach points defined relative to the camera to the camera.

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.BufferWithViews |

