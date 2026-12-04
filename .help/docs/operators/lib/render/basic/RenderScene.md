# RenderScene

*in [Lib.render.basic](README.md)*

Renders a shaded scene into an image that also carries its depth, normals, velocity and camera.

Connect the scene (a [Camera] with draw operators) to Command. The Output is a normal image that every image operator accepts. Post effects that understand render bundles, like [ScreenSpaceLighting] and [TXAA], take depth, normals, velocity and the camera from it, so one connection is enough; an explicitly connected buffer input still wins. The output window shows the bundle after the format, e.g. 1920x1080 RGBA16F +DNV.

The separate buffer outputs are there for operators that need them connected explicitly.

AKA: render, scene, gbuffer

See also: [RenderTarget], [ScreenSpaceLighting], [TXAA]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Command** (Command) | The scene to render, usually a [Camera] with draw operators. |
| **Resolution** (Int2) | Size in pixels. 0×0 uses the requested resolution, e.g. the output window's. |
| **ClearColor** (Vector4) | — |
| **Multisampling** (Int32) | Samples per pixel (1, 2, 4 or 8). 1 is usually right when [TXAA] smooths the edges; multisampling averages normals and velocity at edges. |
| **Environment** (Int32) | — |
| **WithMaterialBuffer** (Boolean) | Also renders base color and material buffers, which post effects like [ScreenSpaceReflections] use for rough and metallic surfaces. Off by default to save memory. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |
| **DepthBuffer** | T3.Core.DataTypes.Texture2D |
| **NormalBuffer** | T3.Core.DataTypes.Texture2D |
| **VelocityBuffer** | T3.Core.DataTypes.Texture2D |

