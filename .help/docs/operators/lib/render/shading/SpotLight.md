# SpotLight

*in [Lib.render.shading](README.md)*

Adds a spot light with a cone gizmo to the connected subgraph.

The light shines from Position toward Target in a cone of ConeAngle degrees. Distance falloff uses Range and Decay like [PointLight]. With the operator selected, the move gizmo moves the light and the rotate gizmo swings Target around it, so the cone keeps its aim while you move it. Spot, point and directional lights share the limit of 8 lights.

Operators with their own lighting (cel shading, hatching, tubes, ribbons) treat it as a point light for now.

AKA: spotlight, cone light, stage light, lamp

See also: [SetSpotLight], [PointLight], [DirectionalLight], [SetShadow]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Command** (Command) | — |
| **Position** (Vector3) | World space position of the light. |
| **Target** (Vector3) | The light points at this point. The rotate gizmo swings it around Position. |
| **IsEnabled** (Boolean) | Turns the light on or off. The connected subgraph is drawn in both cases. |
| **Intensity** (Single) | Brightness of the light. |
| **Color** (Vector4) | Sets the color of the light. |
| **ConeAngle** (Single) | Full opening angle of the cone in degrees. |
| **Softness** (Single) | Part of the cone, from its edge inwards, over which the light fades out. 0 gives a hard edge. |
| **Decay** (Single) | Exponent of the falloff beyond Range. Higher values make the light fade faster with distance. |
| **Range** (Single) | Distance at which the light intensity has dropped to half. The intensity falls off as Intensity / ((distance / Range) ^ Decay + 1). |
| **ShowGizmo** (GizmoVisibility) | Off = The gizmo is never visible<br/>On = The gizmo is always visible<br/>IfSelected = The gizmo is visible while the operator is selected<br/>Inherit = Follows the "Toggle gizmos and floor grid" setting of the output window |
| **GizmoSize** (Single) | Size of the drawn cone. Its opening follows ConeAngle. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

