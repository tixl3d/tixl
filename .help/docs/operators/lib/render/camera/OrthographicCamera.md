# OrthographicCamera

*in [Lib.render.camera](README.md)*

Sets an orthographic camera without perspective distortion for the connected subgraph.

Objects keep their size regardless of their distance to the camera. Note that this projection uses a different z-buffer depth that might be incompatible with other operators like [DepthBufferAsGrayScale]. The Reference output does not provide a camera definition, so it cannot be blended with [BlendCameras].

AKA: ortho, isometric, parallel, 2d

See also: [Camera]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Command** (Command Required) | — |
| **Position** (Vector3) | — |
| **Target** (Vector3) | — |
| **Up** (Vector3) | — |
| **Roll** (Single) | Rolls the camera in degrees. |
| **NearFarClip** (Vector2) | — |
| **Scale** (Single) | Visible height of the view in world units. |
| **AspectRatio** (Single) | For values of 0 or below, the aspect ratio of the current render resolution is used. |
| **Stretch** (Vector2) | Multiplies the visible width (X) and height (Y) independently. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |
| **Reference** | System.Object |

