# DrawCamGizmos

*in [Lib.render.gizmo](README.md)*

Draws gizmos for all cameras in the current composition.

Each camera is drawn as a camera shape at its position and orientation. Cameras that have not been evaluated recently fade out.

See also: [GetAllCameras], [VisualizeCamTrail]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Visibility** (GizmoVisibility) | Controls when the gizmos are drawn. Inherit follows the gizmo toggle of the output window. |
| **Size** (Single) | Scale of the camera gizmos. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

