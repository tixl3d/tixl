# VisibleGizmos

*in [Lib.render.gizmo](README.md)*

Only executes the connected commands if gizmos should be visible.

This is used to build gizmos like [Locator] that can be toggled with the gizmo icon in the output window.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Commands** (Command Required) | — |
| **Visibility** (GizmoVisibility) | Off = Never executed<br/>On = Always executed<br/>IfSelected = Executed while this operator or one of its parent operators is selected<br/>Inherit = Follows the gizmo toggle of the output window |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

