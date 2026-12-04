# SetDirectionalLight

*in [Lib.render.shading](README.md)*

Adds a directional light, like sunlight, to the connected subgraph.

All surfaces are lit along the direction from Position to Target with the same Intensity, independent of distance. Only that direction matters, not where the two points are. With the operator selected, the rotate gizmo swings Target around Position. It shares the limit of 8 lights with point and spot lights. Operators with their own lighting (cel shading, hatching, tubes, ribbons) treat it as a distant point light for now.

AKA: sun, sunlight, distant light, parallel light

See also: [SetPointLight], [SetSpotLight], [SetEnvironment]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Command** (Command) | — |
| **Position** (Vector3) | Start of the light direction. Also places the gizmo. |
| **Target** (Vector3) | The light travels from Position toward this point. |
| **Intensity** (Single) | Brightness of the light. |
| **Color** (Vector4) | Sets the color of the light. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

