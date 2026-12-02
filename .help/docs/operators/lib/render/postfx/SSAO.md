# SSAO

*in [Lib.render.postfx](README.md)*

Adds screen space ambient occlusion (SSAO) to a rendered 3D scene.

The depth buffer is used to estimate how much each surface is exposed to ambient light, darkening creases, corners and contact areas.

AKA: ao, ambientocclusion, occlusion, hbao

See also: [DepthOfField], [SetFog]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Texture2d** (Texture2D Required) | Color buffer of the rendered scene, e.g. from [RenderTarget]. |
| **DepthBuffer** (Texture2D Required) | Depth buffer of the same [RenderTarget]. |
| **NearFarRange** (Vector2) | Near and far clip planes used to linearize the depth buffer. Should match the clip planes of the camera. |
| **NearFarClip** (Vector2) | Distance range in which the effect fades out towards the background. Beyond the second value no occlusion is applied. |
| **Color** (Vector4) | Selects the color which is applied to the parts of the image that are darkened. |
| **BoostShadows** (Vector2) | The first setting controls the bias shifting the whole effect.<br/>The second setting boosts the darker areas. |
| **Passes** (Single) | Controls the fidelity of the effect.<br/>Higher numbers create smoother results at the cost of rendering speed. |
| **Size** (Single) | Increases or decreases the size of the areas which are darkened. |
| **MixOriginal** (Single) | Controls how much the original image is mixed into the result. |
| **MultiplyOriginal** (Single) | Controls how much the original image is multiplied with the result. |
| **NoiseOffset** (Vector2) | Offsets the noise effect. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |
| **DepthBuffer2** | T3.Core.DataTypes.Texture2D |

