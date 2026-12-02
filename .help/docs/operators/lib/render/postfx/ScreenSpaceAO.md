# ScreenSpaceAO

*in [Lib.render.postfx](README.md)*

Darkens creases and contact areas by tracing short rays through the depth and normal buffers of the rendered scene.

Each pixel traces a few random rays around its normal and is darkened by the share that hit something nearby. The noisy result is accumulated over frames, following the camera motion. Compared to [SSAO] it measures Radius in world units and respects the surface direction, but it requires normals and the camera reference.

Requirements:

Render the scene with [RenderScene] and connect only Image: depth, normals, velocity and the camera come with it, and the result passes them on to the next effect. Connected inputs override them.

With a plain [RenderTarget], enable WithNormalBuffer and connect its buffers and the scene camera to the matching inputs.

ColorBleeding also tints surfaces with the color of what those rays hit.

Only content visible on screen can cause occlusion or bleeding. Moving objects need velocity (rendered by [RenderScene]); their shadows on still surfaces fade within a few frames, faster with a lower BlendFactor.

AKA: ambient occlusion, HBAO, GTAO, contact shadows

Tips:

- Use the Occlusion output to tint the shading or apply it to a part of the image.
- Set Radius to match the scale of the details that should be shaded.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D Required) | The rendered scene color. It must come from the same render pass and camera as DepthMap and NormalMap. |
| **DepthMap** (Texture2D) | The scene depth buffer. Only content that writes depth casts or receives occlusion. |
| **NormalMap** (Texture2D) | The NormalBuffer output of the [RenderTarget], which needs WithNormalBuffer enabled. Pixels without a normal use one reconstructed from depth, which looks faceted. |
| **VelocityMap** (Texture2D) | — |
| **CameraReference** (Object) | Reference output of the scene camera ([Camera] or [OrbitCamera]). |
| **Intensity** (Single) | Strength of the darkening. 1 applies the measured occlusion, higher values deepen it. |
| **Radius** (Single) | How far surfaces can darken each other, in world units. Larger values give wider, softer shading and need more steps. |
| **HighlightThreshold** (Single) | Brightness above which occlusion fades out, gone at twice this value, so that glowing HDR materials stay bright. Strongly lit surfaces above it lose occlusion too. Raise it if that happens. |
| **ColorBleeding** (Single) | Adds light picked up from nearby surfaces that the rays hit. It estimates surface colors from the rendered image, so it gives a soft tint rather than accurate indirect light. 0 disables it. |
| **Thickness** (Single) | How deep an object is assumed to be behind its visible surface, in world units. Too high darkens the background around objects, too low loses contact shadows. |
| **RaysPerPixel** (Int32) | Rays per pixel and frame. This has the largest performance cost. More rays reduce noise during motion. |
| **StepsPerRay** (Int32) | Samples along each ray. Increase it for a large Radius when thin details are missed. |
| **BlendFactor** (Single) | Share of the history kept each frame while the image changes. Higher values are smoother but react slower. |
| **MaxAccumulatedFrames** (Int32) | How many frames a still pixel averages before it stops changing. Higher values settle to a cleaner result but take longer, and a moving shadow reaches settled areas later. |
| **NeighborhoodClamp** (Single) | How far the history may differ from the current frame. Lower values follow changes more closely but leave more noise. |
| **DepthRejection** (Single) | Relative camera distance difference above which history is rejected as disoccluded. |
| **Reset** (Boolean) | Ignores the history while enabled, for example after a hard camera cut. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |
| **Occlusion** | T3.Core.DataTypes.Texture2D |

