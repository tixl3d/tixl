# MouseInput

*in [Lib.io.input](README.md)*

Allows the real-time manipulation of any values using the mouse or trackpad.

If the mouse pointer is moved over the output window, the X and Y positions of the mouse can control any parameter. The left mouse button can also be evaluated as a boolean.

HoveredOutputIndex tells which output window the pointer is over: 0 for the first one and for the Player window, 1 for the second, and so on. It is -1 while no output is hovered.

See also: [Vec2ToVec3], [Vector2Components], [BoolToFloat], [Transform], [TransformMesh], [KeyboardInput], [MidiInput]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **DoUpdate** (Boolean) | Allows forcing permanent updating |
| **OutputMode** (Int32) | Defines the method in which the pointer position is to be evaluated. |
| **Scale** (Single) | Multiplies / amplifies the output values |

## Outputs
| Name | Type |
|---|---|
| **Position** | System.Numerics.Vector2 |
| **IsLeftButtonDown** | System.Boolean |
| **Position3d** | System.Numerics.Vector3 |
| **HoveredOutputIndex** | System.Int32 |

