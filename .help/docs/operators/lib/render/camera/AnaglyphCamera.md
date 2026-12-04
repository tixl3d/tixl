# AnaglyphCamera

*in [Lib.render.camera](README.md)*

Renders the connected scene as a red/cyan anaglyph stereo image for viewing with 3D glasses.

The scene is rendered twice from the position and direction of the connected reference camera, shifted left and right by EyeOffet, tinted orange and cyan and combined additively. Each eye pass is run through [DepthOfField].

AKA: stereo, stereoscopic, 3d, redcyan

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Command** (Command) | The scene to render. It must not contain its own camera. |
| **EyeOffet** (Single) | Distance of each eye from the reference camera position. |
| **PlaneSplit** (Single) | Horizontal lens shift applied in opposite directions for both eyes. Adjusts the depth at which both images converge (the screen plane). |
| **CamReference** (Object) | Reference output of a camera (e.g. [Camera]) that defines position and view direction. Required. |
| **FOV** (Single) | Field of view in degrees. The field of view of the reference camera is not used. |
| **FocusDistance** (Single) | Focus distance of the [DepthOfField] applied to each eye. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

