# PointLight

*in [Lib.render.shading](README.md)*

Adds a point light with a transform gizmo to the connected subgraph.

The light illuminates geometry drawn with PBR and other shaded draw operators using Color, Intensity, Range and Decay. Up to 8 point lights can be used at the same time, e.g. by chaining several of them before the camera.

Note that scenes are also lit by an environment map. Without a [SetEnvironment], a default environment is used.

AKA: light, lamp, omni, bulb

See also: [SetPointLight], [SetEnvironment], [Locator]

Also check out the [HowToDrawThings] tutorial.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Command** (Command) | — |
| **Position** (Vector3) | World space position of the light. |
| **Intensity** (Single) | Brightness of the light. |
| **Color** (Vector4) | Sets the color of the light. |
| **IsEnabled** (Boolean) | Turns the light on or off. The connected subgraph is drawn in both cases. |
| **ShowGizmo** (GizmoVisibility) | Off = The gizmo is never visible<br/>On = The gizmo is always visible<br/>IfSelected = The gizmo is visible while the operator is selected<br/>Inherit = Follows the "Toggle gizmos and floor grid" setting of the output window |
| **GizmoSize** (Single) | Size of the drawn gizmo. |
| **Decay** (Single) | Exponent of the falloff beyond Range. Higher values make the light fade faster with distance. |
| **Range** (Single) | Distance at which the light intensity has dropped to half. The intensity falls off as Intensity / ((distance / Range) ^ Decay + 1). |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

