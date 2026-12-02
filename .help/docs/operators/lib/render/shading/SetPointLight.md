# SetPointLight

*in [Lib.render.shading](README.md)*

Adds a point light without a gizmo to the connected subgraph.

The light illuminates geometry drawn with PBR and other shaded draw operators using Color, Intensity, Range and Decay. Up to 8 point lights can be used at the same time. For a light with an interactive gizmo use [PointLight].

Note that scenes are also lit by an environment map. Without a [SetEnvironment], a default environment is used.

AKA: light, lamp, omni, bulb

See also: [PointLight], [SetEnvironment]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Command** (Command) | — |
| **Position** (Vector3) | World space position of the light. |
| **Intensity** (Single) | Brightness of the light. |
| **Color** (Vector4) | Sets the color of the light. |
| **Range** (Single) | Distance at which the light intensity has dropped to half. The intensity falls off as Intensity / ((distance / Range) ^ Decay + 1). |
| **Decay** (Single) | Exponent of the falloff beyond Range. Higher values make the light fade faster with distance. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

