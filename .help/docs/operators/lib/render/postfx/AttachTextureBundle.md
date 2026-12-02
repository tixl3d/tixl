# AttachTextureBundle

*in [Lib.render.postfx](README.md)*

Passes the render bundle (depth, normal, velocity and camera) of BundleFrom on to Texture.

Use it at the end of post effects that keep the scene's geometry, like lighting, anti-aliasing or color grading, so effects further down the stack still find the buffers without extra connections.

See also: [HandleTextureBundle], [RenderScene]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Texture** (Texture2D Required) | The effect's result. |
| **BundleFrom** (Texture2D) | The image whose bundle is passed on, usually the effect's input image. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

