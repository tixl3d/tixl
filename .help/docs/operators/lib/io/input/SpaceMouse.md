# SpaceMouse

*in [Lib.io.input](README.md)*

Reads the translation, rotation and buttons of a 3Dconnexion SpaceMouse.

Translation and Rotation are about -1..1 at full deflection, in TiXL's axes: X right, Y up, and pushing the cap away is -Z. The State dictionary holds the same values plus Button0 and Button1. While the SpaceMouse flies the camera (Settings → Input Devices → SpaceMouse → Use for), the outputs stay at rest.

On Linux the device is read directly, without spacenavd; the settings show whether it was found and how to grant access. In the Player it always drives operators.

AKA: 3D mouse, SpaceNavigator

Use in combination with [SelectFloatFromDict], [SelectBoolFromFloatDict] or the Vector3 outputs directly.

## Outputs
| Name | Type |
|---|---|
| **State** | T3.Core.DataTypes.Dict`1[System.Single] |
| **Translation** | System.Numerics.Vector3 |
| **Rotation** | System.Numerics.Vector3 |
| **IsConnected** | System.Boolean |

