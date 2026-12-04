# SetEnvironment

*in [Lib.render.shading](README.md)*

Sets the environment map used for image-based lighting (IBL) and reflections by PBR draw operators in the connected subgraph, and optionally draws it as background.

The Texture can be an equirectangular image (e.g. an HDRI loaded with [LoadImage]), which is converted to a cube map internally, or a cube map from [TextureToCubeMap]. The environment is prefiltered into mip levels for different roughness values: sharp reflections in the highest resolution and blurry diffuse light in the lower levels. Because a single very bright pixel (e.g. the sun) can brighten the complete diffuse reflection, this computation is expensive and should not be done every frame for high resolution maps.

For the background to be aligned correctly, the camera must come after the environment, e.g. [DrawMesh] -> [SetMaterial] -> [PointLight] -> [SetEnvironment] -> [Camera].

AKA: ibl, hdri, skybox, reflection, cubemap

See also: [TextureToCubeMap], [SetMaterial], [PointLight]

Also check out the [HowToDrawThings] tutorial.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **SubTree** (Command Required) | — |
| **Texture** (Texture2D Relevant) | Equirectangular image or cube map. If not connected, the Fallback environment is used. |
| **UpdateLive** (Boolean) | Recomputes the prefiltered environment when the image or exposure changes. This allows animated Exposure values and live images but can significantly decrease rendering performance. |
| **Exposure** (Single) | Brightness with which the scene is lit by the environment.<br/><br/>Changes are only applied while UpdateLive is enabled. |
| **RenderBackground** (Boolean) | If turned on the environment will be visible to the camera by being mapped on a sphere mesh around the scene. |
| **BackgroundBlur** (Single) | Defines how much the image on the sphere in the background is blurred.<br/> |
| **BackgroundColor** (Vector4) | Tints the background with the selected color.<br/><br/>Does not affect the color of the light and/or reflection. |
| **BackgroundDistance** (Single) | Sets the radius for the sphere mesh that surrounds the scene.<br/><br/>ProTip: Clipping of the background can be prevented either by this setting or by the "NearFarClip" settings in the used camera. |
| **QualityFactor** (Single) | Factor applied to the sample count used for prefiltering the roughness levels.<br/>With UpdateLive enabled this has a significant impact on performance, so reduce it until artifacts become visible. |
| **Orientation** (Single) | Rotates an equirectangular Texture around the vertical axis. |
| **Fallback** (Int32) | Environment used if no Texture is connected: 0 = studio, 1 = church interior, 2 = black. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

