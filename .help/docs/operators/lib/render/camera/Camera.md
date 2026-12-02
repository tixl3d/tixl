# Camera

*in [Lib.render.camera](README.md)*

Sets a perspective camera for the connected subgraph.

The camera looks from Position to Target. The Reference output can be connected to other operators like [ReuseCamera], [BlendCameras], [CamPosition] or [TXAA]. While the camera is selected, the output window view can be used to interactively move it.

AKA: view, perspective, lookat

See also: [OrbitCamera], [OrthographicCamera], [ActionCamera], [BlendCameras]

Also check out the [HowToDrawThings] tutorial.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Command** (Command Required) | The subgraph to render with this camera. |
| **Position** (Vector3) | X (-left / +right), Y (-down / +up), Z (-forward / +backwards) coordinates of the current view position. <br/><br/>The default z-position is 2.41 behind the centered scene origin so that a [Layer2d] with a size of 2 precisely fills the screen height for a Field of View (FOV) of 45°. |
| **Target** (Vector3) | The view target of the camera. The line between the Position and the Target defines the view direction. |
| **FieldOfView** (Single) | Defines the field of view (FOV) or focal length of the camera in degrees |
| **Roll** (Single) | Rotates the camera right/left |
| **PositionOffset** (Vector3) | Additional offset to the camera position. See AlsoOffsetTarget. |
| **AlsoOffsetTarget** (Boolean) | If enabled, PositionOffset moves the camera in its own view space and the view direction is kept. If disabled, PositionOffset moves the camera position in world space while it keeps looking at the Target. |
| **RotationOffset** (Vector3) | Additional rotation in degrees (X: pitch, Y: yaw, Z: roll) applied in camera space after aiming at the target. |
| **LensShift** (Vector2) | Shifts the projection without rotating the camera (off-axis projection). Useful for architectural perspective or splitting views. |
| **ClipPlanes** (Vector2) | Defines the start and end of the area in which objects are rendered by the camera. |
| **AspectRatio** (Single) | Enforces a fixed aspect ratio for the camera view.<br/>For values of 0 or below, the aspect ratio of the current render resolution is used. With a positive value, the content gets stretched if the output has a different aspect ratio. |
| **Up** (Vector3) | Defines a helping vector to control the rotation of the camera. If the view direction approaches the Up-Vector, camera motion becomes unstable because of gimbal lock.<br/><br/>This needs to be adjusted in cases where the camera needs to point directly up or down. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |
| **Reference** | System.Object |

