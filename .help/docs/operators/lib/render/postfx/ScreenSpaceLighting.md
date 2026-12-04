# ScreenSpaceLighting

*in [Lib.render.postfx](README.md)*

Adds contact shading, color bleeding and reflections of what is visible on screen, using the depth, normal and velocity buffers of the rendered scene.

It combines [ScreenSpaceAO], [ScreenSpaceReflections] and [TXAA] in one operator with shared inputs, so that reflections show the already shaded image. Use those operators directly to control their temporal settings separately.

Requirements:

Render the scene with [RenderScene] and connect only Image: depth, normals, velocity and the camera come with it, and the result passes them on to the next effect. Connected inputs override them.

With a plain [RenderTarget], enable WithNormalBuffer and WithVelocityBuffer, and connect its buffers and the scene camera to the matching inputs.

Only content visible on screen contributes. The whole scene is treated as one material; the Occlusion and Reflections outputs allow applying the effects through a mask.

AKA: SSGI, global illumination, indirect light, SSR, SSAO

Tips:

- Noise fades over a few seconds after movement. Lower MaxAccumulatedFrames settles faster but leaves more grain.
- Thin lines stay smoothest when they are at least one pixel wide.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D Required) | The rendered scene color. It must come from the same render pass and camera as DepthMap and NormalMap. |
| **DepthMap** (Texture2D) | The scene depth buffer. Only content that writes depth takes part. |
| **NormalMap** (Texture2D) | The NormalBuffer output of the [RenderTarget], which needs WithNormalBuffer enabled. |
| **VelocityMap** (Texture2D) | — |
| **CameraReference** (Object) | Reference output of the scene camera ([Camera] or [OrbitCamera]). |
| **OcclusionIntensity** (Single) | Strength of the darkening in creases and contact areas. 0 disables it. |
| **OcclusionRadius** (Single) | How far surfaces can darken and tint each other, in world units. |
| **OcclusionThickness** (Single) | How deep an object is assumed to be behind its visible surface, for occlusion and bleeding. |
| **RaysPerPixel** (Int32) | Occlusion rays per pixel and frame. More rays reduce noise during motion and cost more. |
| **StepsPerRay** (Int32) | Samples along each occlusion ray. Increase it for a large OcclusionRadius. |
| **ColorBleeding** (Single) | Adds light picked up from nearby surfaces. It estimates surface colors from the rendered image, so it gives a soft tint rather than accurate indirect light. |
| **HighlightThreshold** (Single) | Brightness above which occlusion and reflections fade out, gone at twice this value, so that glowing HDR materials keep their strength for [Bloom]. Strongly lit surfaces above it are affected too. Raise it if contact shading goes missing there. |
| **ReflectionIntensity** (Single) | Multiplier for the reflection strength after the Fresnel term. 0 hides reflections. |
| **Reflectivity** (Single) | Reflection strength when looking straight at a surface. It rises toward 1 at grazing angles. |
| **Roughness** (Single) | Scatters the reflection rays into blurred reflections, which take longer to settle. |
| **MaxDistance** (Single) | Longest reflection ray in world units. |
| **ReflectionThickness** (Single) | How far behind a surface a reflection ray still counts as hitting it, in world units. |
| **MaxSteps** (Int32) | Steps per reflection ray. This is the main performance control for reflections. |
| **EdgeFade** (Single) | Screen margin over which reflections fade out. |
| **BlendFactor** (Single) | Share of the history kept each frame while the image changes. |
| **MaxAccumulatedFrames** (Int32) | How many frames a still pixel averages before it stops changing. Higher values settle cleaner but take longer. |
| **NeighborhoodClamp** (Single) | How far the history may differ from the current frame. |
| **DepthRejection** (Single) | Relative camera distance difference above which history is rejected as disoccluded. |
| **Reset** (Boolean) | Ignores the history while enabled, for example after a hard camera cut. |
| **AntiAliasing** (Boolean) | Smooths edges by accumulating frames rendered with sub-pixel camera jitter, as [TXAA] does. All content must write depth, otherwise it can smear while the camera moves. Disable it to use a separate [TXAA] or for a sharper image. |
| **AntiAliasingBlend** (Single) | How much of the accumulated image is kept each frame. Higher values are smoother but react slower. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |
| **Occlusion** | T3.Core.DataTypes.Texture2D |
| **Reflections** | T3.Core.DataTypes.Texture2D |

