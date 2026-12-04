# SetSpotLight

*in [Lib.render.shading](README.md)*

Adds a spot light to the connected subgraph.

The light shines from Position toward Target in a cone of ConeAngle degrees and fades out over the outer Softness part of the cone. With the operator selected, the move gizmo moves the light and the rotate gizmo swings Target around it. Distance falloff works like [SetPointLight]. Spot and point lights share the limit of 8 lights. Operators with their own lighting (cel shading, hatching, tubes, ribbons) treat it as a point light for now.

AKA: spotlight, cone light, lamp

See also: [SetPointLight], [SetDirectionalLight], [SetShadow]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Command** (Command) | — |
| **Position** (Vector3) | World space position of the light. |
| **Target** (Vector3) | World space point the light points at. |
| **Intensity** (Single) | Brightness of the light. |
| **Color** (Vector4) | Sets the color of the light. |
| **ConeAngle** (Single) | Full opening angle of the cone in degrees. |
| **Softness** (Single) | Part of the cone, from its edge inwards, over which the light fades out. 0 gives a hard edge. |
| **Range** (Single) | Distance at which the light intensity has dropped to half. The intensity falls off as Intensity / ((distance / Range) ^ Decay + 1). |
| **Decay** (Single) | Exponent of the falloff beyond Range. Higher values make the light fade faster with distance. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

