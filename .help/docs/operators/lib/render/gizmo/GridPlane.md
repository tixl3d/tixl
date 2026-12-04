# GridPlane

*in [Lib.render.gizmo](README.md)*

Draws an infinite-looking floor grid with smooth lines computed in a fragment shader.

This is what is visible in the viewport when "show gizmo and floor grid" is activated in an output window. Because the grid is drawn by a shader, it is not affected by [SetFog]; use [DrawLineGrid] for line geometry instead.

AKA: floor, grid, graticule

See also: [DrawLineGrid]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Color** (Vector4) | — |
| **Size** (Single) | Defines how far the grid extends into the distance |
| **Scale** (Single) | Defines the distance between the lines in the grid |
| **Rotation** (Vector3) | Rotates the grid plane in degrees. The default of 90 on X aligns it to the floor.<br/><br/>The shader does not support all orientations and produces unpredictable results at some angles. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

