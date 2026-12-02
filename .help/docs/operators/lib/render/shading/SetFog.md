# SetFog

*in [Lib.render.shading](README.md)*

Adds distance fog to the connected subgraph.

The fog is applied by the draw operators (e.g. [DrawMesh], [DrawLines]) based on the distance to the camera. It increases from the camera position and fully covers the content at Distance.

AKA: haze, mist, atmosphere, depthcue

Tips:
- Fog is computed per vertex in most draw operators. If large meshes (e.g. a ground plane) are not properly covered, increase their tessellation.
- Use the alpha channel of Color to fade the fog effect.
- [ColorGradeDepth] colors distant objects differently than close ones as a post effect.

See also: [SetEnvironment], [DepthBufferAsGrayScale], [ColorGradeDepth]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Command** (Command) | — |
| **Distance** (Single) | Distance from the camera at which the fog fully covers the content. 0 disables the fog. |
| **Bias** (Single) | Exponent of the fog gradient. Values above 1 keep close areas clear and let the fog increase steeply towards Distance. Values below 1 make the fog appear close to the camera. |
| **Color** (Vector4) | Color of the fog. The alpha channel controls the fog strength. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

