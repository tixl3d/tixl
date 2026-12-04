# ResetSubtreeTrigger

*in [Lib.flow](README.md)*

Forces the complete connected subtree to be invalidated and re-evaluated when Trigger is set.

Trigger is reset to false after it was handled, so it acts like a button. The command is executed every frame regardless.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Command** (Command) | — |
| **Trigger** (Boolean) | Invalidates the subtree once and resets itself to false. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

