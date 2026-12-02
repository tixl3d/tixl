# ScreenSpaceReflections

*in [Lib.render.postfx](README.md)*

Adds reflections of what is visible on screen to surfaces, using the depth and normal buffers of the rendered scene.

Rays are traced through the depth buffer from each pixel. Hits are accumulated over frames with the camera motion, following the reflected image rather than the surface so that mirror reflections stay stable while the camera moves. As with [TXAA], moving objects are only handled by the color clamp.

Requirements:

Render the scene with [RenderScene] and connect only Image: depth, normals, velocity and the camera come with it, and the result passes them on to the next effect. Connected inputs override them.

With a plain [RenderTarget], enable WithNormalBuffer and connect its buffers and the scene camera to the matching inputs. Only shaders that output normals reflect, such as [DrawMesh] and [DrawPointsShaded].

Only content visible on screen can be reflected. Where a ray finds nothing, the original image remains, including any reflections from [SetEnvironment].

With WithMaterialBuffer on in [RenderScene] (or a material buffer connected), surfaces drawn with PBR shading use their own material from [SetMaterial]: rough surfaces get blurred reflections and fade out when very rough, metals reflect in their base color, and Specular scales the reflection. Without it, the whole scene is treated as one material; to limit reflections to certain surfaces, combine the Reflections output with the image through a mask.

AKA: SSR, screen space reflections, realtime reflections

Tips:

- Place [TXAA] after this operator to clean up the remaining edges.
- Keep MaxSteps low and raise it only when reflections break apart.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D Required) | The rendered scene color. It must come from the same render pass and camera as DepthMap and NormalMap. |
| **DepthMap** (Texture2D) | The scene depth buffer. All content that should appear in reflections must write depth. |
| **NormalMap** (Texture2D) | The NormalBuffer output of the [RenderTarget], which needs WithNormalBuffer enabled. Pixels without a normal do not reflect. |
| **VelocityMap** (Texture2D) | — |
| **MaterialMap** (Texture2D) | Overrides the material buffer of the image's render bundle. With it, roughness, metalness and specular come from the surfaces instead of the parameters. |
| **BaseColorMap** (Texture2D) | Overrides the base color buffer of the image's render bundle. Metallic surfaces tint their reflection with it. |
| **CameraReference** (Object) | Reference output of the scene camera ([Camera] or [OrbitCamera]). |
| **Intensity** (Single) | Multiplier for the reflection strength after the Fresnel term. |
| **Reflectivity** (Single) | Reflection strength when looking straight at a surface. It rises toward 1 at grazing angles. Dielectrics are near 0.04, polished metals near 1. With a material buffer, metallic surfaces reflect with their base color instead. |
| **Roughness** (Single) | Scatters the rays. Accumulation averages the noise into blurred reflections, so higher values take longer to settle. Surfaces with a material buffer use their own roughness instead. |
| **HighlightThreshold** (Single) | Brightness above which reflections fade out, gone at twice this value, so that glowing HDR materials stay bright. Strongly lit surfaces above it lose reflections too. Raise it if that happens. |
| **MaxDistance** (Single) | Longest reflection ray in world units. Reflections fade out toward this distance. |
| **Thickness** (Single) | How far behind a surface in the depth buffer a ray still counts as hitting it, in world units. Too low lets rays pass through objects, too high makes reflections smear behind them. |
| **MaxSteps** (Int32) | Number of ray steps per pixel. This is the main performance control. Increase it when long rays miss thin objects. |
| **EdgeFade** (Single) | Screen margin over which reflections fade out, because a ray leaving the image has nothing to show. |
| **BlendFactor** (Single) | Share of the history kept each frame while the image changes. Higher values are smoother but react slower. |
| **MaxAccumulatedFrames** (Int32) | How many frames a still pixel averages before it stops changing. Higher values settle to a cleaner result but take longer, and a moving shadow reaches settled areas later. |
| **NeighborhoodClamp** (Single) | Widens the color range the history is allowed to differ from the current frame. Higher values smooth rough reflections at the risk of ghosting. |
| **DepthRejection** (Single) | Relative camera distance difference above which history is rejected as disoccluded. |
| **Reset** (Boolean) | Ignores the history while enabled, for example after a hard camera cut. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |
| **Reflections** | T3.Core.DataTypes.Texture2D |

