# VisualizePoints

*in [Lib.point.draw](README.md)*

Visualizes the positions, order, orientation and attributes of points.

The visualization is drawn as a gizmo; its default visibility can be toggled with the "Gizmo" toggle in the output window.

Understanding the size, order and orientation of points in space can be crucial for content creation. Depending on the use case, this operator can show:

- The centers
- The F1 attribute, represented by the scale of the center points
- The attributes as a table connected to the points
- The orientation with its axes: x (right), y (up), z (forward)
- The orientation as sprites (indicated with an "F")
- The velocity of simulated points

Tips:
- Take a look at the presets.

Also check out the [HowToUsePoints] tutorial.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Points** (BufferWithViews Required) | — |
| **Visibility** (GizmoVisibility) | — |
| **ShowCenterPoints** (Boolean) | — |
| **ShowAxis** (Boolean) | — |
| **ShowIndices** (Boolean) | — |
| **Size** (Single) | — |
| **LineThickness** (Single) | — |
| **Color** (Vector4) | — |
| **PointSize** (Single) | — |
| **ShowAttributeList** (Boolean) | — |
| **StartIndex** (Int32) | — |
| **ShowVelocity** (Boolean) | — |
| **ShowSpritePlane** (Boolean) | — |
| **SpriteSize** (Single) | — |
| **ShowXyRadius** (Boolean) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

