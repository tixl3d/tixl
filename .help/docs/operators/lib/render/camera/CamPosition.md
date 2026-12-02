# CamPosition

*in [Lib.render.camera](README.md)*

Returns the position, view direction and aspect ratio of a camera.

If CamReference is connected, the properties of that camera are returned. Otherwise the camera of the current evaluation context is used, which requires the Command output to be evaluated within the camera's subgraph. This is useful for positioning or emitting things in front of the camera.

The values are only updated once per frame.

See also: [CurrentCamMatrices], [Locator]

## Outputs
| Name | Type |
|---|---|
| **Command** | T3.Core.DataTypes.Command |
| **Position** | System.Numerics.Vector3 |
| **Direction** | System.Numerics.Vector3 |
| **AspectRatio** | System.Single |

