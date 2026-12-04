# DirectionalLight

*in [Lib.render.shading](README.md)*

Adds a directional light, like sunlight, with an arrow gizmo to the connected subgraph.

All surfaces are lit along the direction from Position to Target with the same Intensity, independent of distance. Position only places the gizmo. With the operator selected, the move gizmo moves the arrow and the rotate gizmo swings Target around it. It shares the limit of 8 lights with point and spot lights.

AKA: sun, sunlight, distant light, parallel light

See also: [SetDirectionalLight], [SpotLight], [PointLight], [SetEnvironment]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Command** (Command) | — |
| **Position** (Vector3) | Where the gizmo is drawn. Only the direction from Position to Target affects the light. |
| **Target** (Vector3) | The light travels from Position toward this point. With the operator selected, the rotate gizmo swings it around Position. |
| **Intensity** (Single) | Brightness of the light. |
| **Color** (Vector4) | Sets the color of the light and the gizmo. |
| **IsEnabled** (Boolean) | Turns the light on or off. The connected subgraph is drawn in both cases. |
| **ShowGizmo** (GizmoVisibility) | Off = The gizmo is never visible<br/>On = The gizmo is always visible<br/>IfSelected = The gizmo is visible while the operator is selected<br/>Inherit = Follows the setting of the Output window |
| **GizmoSize** (Single) | Size of the drawn arrow. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

