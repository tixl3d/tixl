# ReuseCamera

*in [Lib.render.camera](README.md)*

Sets the view and projection of another camera for the connected subgraph.

This can be helpful for reusing an animated [Camera] for several [RenderTarget]s.

See also: [BlendCameras], [Camera]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Command** (Command Required) | — |
| **CameraReference** (Object Required) | Reference output of a camera, e.g. [Camera] or [OrbitCamera]. Required. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

