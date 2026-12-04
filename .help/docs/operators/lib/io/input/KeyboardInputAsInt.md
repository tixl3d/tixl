# KeyboardInputAsInt

*in [Lib.io.input](README.md)*

Returns integer values from 0 to 9 for pressed numeric keys.

See also: [KeyboardInput]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Zone** (Int32) | NumRow: number keys above the letters.<br/>Numpad: number keys on the numeric keypad. |
| **Mode** (Int32) | IsDown: returns the number while the key is held and 0 otherwise.<br/>KeepActive: keeps the last pressed number after release. |

## Outputs
| Name | Type |
|---|---|
| **PressedNumber** | System.Int32 |

