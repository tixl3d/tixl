# RenderTarget

*in [Lib.image.generate.basic](README.md)*

Renders 3D content (meshes, points, lines, drawing commands) into a 2D texture.

This is the primary method of converting a 3D scene into an image, which is required for all image effects and many other applications. It also outputs a depth buffer for effects like [DepthOfField] or [ColorGradeDepth].

AKA: render, framebuffer, rendertexture, rtt

See also: [UseTextureReference]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Command** (Command Required) | — |
| **Resolution** (Int2) | Overrides the default resolution or the resolution of the Output window.<br/><br/>If the resolution is:<br/>- [0,0], the current resolution requested by the Output window is used.<br/>- For image fx operators, negative resolutions will use the incoming resolution.<br/><br/>All other settings use custom resolutions. <br/>The maximum resolution depends on your graphics hardware and is normally 16k.<br/> |
| **Clear** (Boolean) | — |
| **ClearColor** (Vector4) | Defines the RGBA value of the world background.<br/><br/>This setting can be transparent to composite the rendered image over another background. |
| **Multisampling** (Int32) | Selects the quality level of the Multisample anti-aliasing (MSAA). <br/><br/>Higher values create smoother and less pixelated results but can have a high performance impact on slow GPUs (Graphics Cards).<br/><br/>For details see: https://en.wikipedia.org/wiki/Multisample_anti-aliasing |
| **TextureFormat** (Format) | — |
| **WithDepthBuffer** (Boolean) | A depth buffer is required for correct occlusion (Z-buffer sorting). Combining a depth buffer with multisampling requires internal downsampling, which roughly doubles GPU memory consumption. |
| **WithNormalBuffer** (Boolean) | — |
| **WithVelocityBuffer** (Boolean) | — |
| **WithMaterialBuffer** (Boolean) | Adds a base color and a material buffer (8 bit each) for post effects that reflect or relight the scene, written by PBR draws. Also enables the normal and velocity buffers. |
| **AttachBundle** (Boolean) | Attaches depth, normal and velocity buffers and the rendered camera to the color image, so post effects like [ScreenSpaceLighting] find them without extra connections. [RenderScene] turns this on. |
| **GenerateMips** (Boolean) | — |
| **TextureReference** (RenderTargetReference) | Allows accessing the texture with [UseTextureReference] to implement feedback effects. |
| **EnableUpdate** (Boolean) | Enables or disables rendering. Connect a [Once] to keep the image after an initial update. |

## Outputs
| Name | Type |
|---|---|
| **ColorBuffer** | T3.Core.DataTypes.Texture2D |
| **DepthBuffer** | T3.Core.DataTypes.Texture2D |
| **NormalBuffer** | T3.Core.DataTypes.Texture2D |
| **VelocityBuffer** | T3.Core.DataTypes.Texture2D |
| **BaseColorBuffer** | T3.Core.DataTypes.Texture2D |
| **MaterialBuffer** | T3.Core.DataTypes.Texture2D |

