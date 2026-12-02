# VisualizeCamTrail

*in [Lib.render.camera.analyze](README.md)*

Visualizes a camera movement by drawing camera gizmos of the connected camera at several points in time.

The camera is evaluated at evenly spaced time offsets before and after the current time, and each sample is drawn as a gizmo colored along a gradient. This must be rendered with another camera to be visible.

AKA: onionskin, path, trail

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **CamReference** (Object) | Reference output of the camera to visualize, e.g. from [Camera]. |
| **Steps** (Int32) | Number of drawn camera gizmos (1 to 11). |
| **TimeRange** (Single) | Time offset before and after the current time that is covered by the gizmos. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Command |

