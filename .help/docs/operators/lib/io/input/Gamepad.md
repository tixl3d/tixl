# Gamepad

*in [Lib.io.input](README.md)*

Reads the sticks, triggers and buttons of a game controller as a dictionary.

Controllers are numbered in the order they were connected, up to four. Xbox, PlayStation and Switch controllers share one layout: A is the bottom face button. While the editor uses the controller (switched with the controller icon in the menu bar), the outputs report a released controller.

Use in combination with these operators:
ThumbSticks: [SelectVec2FromDict]
Buttons: [SelectBoolFromFloatDict]
Triggers: [SelectFloatFromDict]
Check the example: [GamePadExample]

## Outputs
| Name | Type |
|---|---|
| **State** | T3.Core.DataTypes.Dict`1[System.Single] |
| **IsConnected** | System.Boolean |

