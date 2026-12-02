# SetTime

*in [Lib.numbers.anim.time](README.md)*

Overrides the animation time of a sub-command graph.

See also: [TimeClip], [Time]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **SubTree** (Command Required) | — |
| **NewTime** (Single Relevant) | The new time, or an offset to the current time when OffsetMode is relative. |
| **OffsetMode** (Int32) | - Absolute: Sets the time of the connected SubTree to NewTime.<br/>- Relative: Adds NewTime to the current time.<br/>- GlobalAbsolute: Only without a connected SubTree: sets the time of the current context. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Command |

