# GodRays

*in [Lib.render.postfx](README.md)*

Draws light rays (god rays) from a light position, using the depth buffer to let scene objects occlude the rays.

The rays are rendered in a first pass, radially blurred in a second pass and added on top of the original image.

AKA: lightshafts, volumetric, crepuscular, sunbeams

Tips:
- Use the position of a [Locator] for both a [PointLight] and LightPosition.

See also: [LightRaysFx], [MotionBlur], [DepthOfField], [ChromaticAbberation], [Glow]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D Required) | Color buffer of the rendered scene, e.g. from [RenderTarget]. |
| **DepthBuffer** (Texture2D Required) | Depth buffer of the same [RenderTarget]. |
| **CameraReference** (Object Required) | Reference output of the [Camera] used to render the scene. Required to project the light position. |
| **LightPosition** (Vector3 Required) | World space position of the light source. |
| **RayColor** (Vector4) | Selects a color that is multiplied with the rays |
| **OriginalColor** (Vector4) | Tints / Multiplies a color with the original image input |
| **Samples** (Int32) | Controls the amount of samples.<br/>Higher values create smoother and brighter results at the price of performance |
| **CenterIntensity** (Single) | Intensity of the rays close to the light source. |
| **RayIntensity** (Single) | Defines the brightness of the beams |
| **Decay** (Single) | Defines the degree to which the effect decreases with greater distance from the light source. |
| **ShiftDepth** (Single) | Shifts the depth at which objects start to occlude the rays. |
| **Size** (Single) | Length of the rays. |
| **Offset** (Single) | Shifts the radial blur of the rays along the ray direction. |
| **BlurSamples** (Int32) | Amount of Blur samples |
| **BlurSize** (Single) | Size of the blur effect |
| **BlurOffset** (Single) | Currently not used. |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

