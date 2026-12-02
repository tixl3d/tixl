# DrawLineGrid

*in [Lib.render.gizmo](README.md)*

Draws a grid of lines with line geometry.

This might be useful for debugging or as content. Unlike [GridPlane], the lines are actual geometry and are affected by [SetFog].

AKA: floor, grid, graticule

See also: [GridPlane]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **UniformScale** (Single) | Scales the whole grid. At 1 the grid spans 100 units. |
| **Color** (Vector4) | — |
| **LineWidth** (Single) | — |
| **BlendMod** (Int32) | — |
| **Segments** (Int2) | — |
| **Orientation** (Int32) | Selects the plane the grid is aligned to. |
| **ShowAxis** (Boolean) | Additionally draws colored x, y and z axis lines. |
| **EnableZTest** (Boolean) | Enables depth testing and writing for the grid lines. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

