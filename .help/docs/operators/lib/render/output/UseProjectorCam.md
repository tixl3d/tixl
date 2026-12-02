# UseProjectorCam

*in [Lib.render.output](README.md)*

Renders its content through a setup output's projector camera.

Sets the view from the referenced output's calibrated (or manual) projector camera before evaluating the connected content, so 3D geometry aligned to the physical stage lands correctly on that projector, with no corner-pin warp. Wire the rendered result through a [RenderTarget] into a [SendToOutput] bound to the same output.

AKA: projector, mapping camera, calibration, stage, 3d

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Command** (Command Required) | — |
| **OutputRef** (Guid) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |
| **Reference** | System.Object |

