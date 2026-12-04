# HandleTextureBundle

*in [Lib.render.postfx](README.md)*

Resolves the buffers and camera a post effect needs.

A connected DepthMap, NormalMap, VelocityMap or CameraReference wins. Otherwise the value comes from the render bundle carried by the Image, which [RenderScene] attaches. The output window shows a bundle as "+DNV" after the texture format.

Use it inside post effects so they work with just the image connected.

See also: [AttachTextureBundle], [RenderScene], [ScreenSpaceLighting]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D Required) | The rendered image whose bundle provides the buffers. |
| **DepthMap** (Texture2D) | Overrides the depth buffer from the bundle. |
| **NormalMap** (Texture2D) | Overrides the normal buffer from the bundle. |
| **VelocityMap** (Texture2D) | Overrides the velocity buffer from the bundle. |
| **BaseColorMap** (Texture2D) | Overrides the base color buffer of the image's render bundle. |
| **MaterialMap** (Texture2D) | Overrides the material buffer of the image's render bundle. |
| **CameraReference** (Object) | Overrides the camera from the bundle, e.g. to light the scene from a different camera than the one it was rendered with. |

## Outputs
| Name | Type |
|---|---|
| **Depth** | T3.Core.DataTypes.Texture2D |
| **Normal** | T3.Core.DataTypes.Texture2D |
| **Velocity** | T3.Core.DataTypes.Texture2D |
| **BaseColor** | T3.Core.DataTypes.Texture2D |
| **Material** | T3.Core.DataTypes.Texture2D |
| **Camera** | System.Object |

