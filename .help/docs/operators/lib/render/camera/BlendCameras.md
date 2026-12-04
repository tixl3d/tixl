# BlendCameras

*in [Lib.render.camera](README.md)*

Smoothly blends between multiple cameras by using a floating point index.

The position, target, roll, field of view and other camera properties of the two neighboring cameras are interpolated. The result is applied to the connected Command and is also available as a camera reference output, e.g. for [ActionCamera] or [ReuseCamera].

AKA: switcher, cut, crossfade

See also: [Camera], [ReuseCamera]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Command** (Command Required) | — |
| **CameraReferences** (Object Required) | Reference outputs of the cameras to blend between, e.g. from [Camera]. Their own Command inputs do not need to be connected. |
| **Index** (Single) | Selects the camera. Fractional values blend between neighboring cameras, e.g. 1.5 is halfway between the second and third camera. Clamped to the number of connected cameras. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |
| **CameraReference** | System.Object |

