# RotateTowards

*in [Lib.render.transform](README.md)*

Rotates the connected subgraph so that its positive z-axis points towards the camera or a target position.

The rotation is computed from the current position of the subgraph's origin.

AKA: lookat, aim, billboard, face, track

Tips:
- Use the Pos output of a [Locator] as AlternativeTarget for a visible target with an interactive gizmo.

See also: [RotateAroundAxis], [Transform], [Locator]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Command** (Command Required) | The subgraph to rotate. |
| **AlternativeTarget** (Vector3) | World space target position used in TowardsPosition mode, e.g. from a [Locator]. |
| **RotationOffset** (Vector3) | Additional rotation in degrees applied before aiming. |
| **LookTowards** (Int32) | TowardsCamera = Points at the position of the current camera<br/>TowardsPosition = Points at AlternativeTarget |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

