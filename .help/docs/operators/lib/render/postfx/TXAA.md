# TXAA

*in [Lib.render.postfx](README.md)*

Temporal anti-aliasing (TXAA) that smooths edges and reduces specular flickering by accumulating frames rendered with sub-pixel camera jitter.

The previous result is reprojected with the camera motion (reconstructed from the depth map and the camera reference), so the accumulation stays stable while the camera moves. The required sub-pixel jitter is applied automatically by [Camera] and [OrbitCamera] through the render pass state that this operator sets while rendering.

Requirements:

- All rendered content must write to the depth buffer. Content without depth (e.g. [Layer2d] with depth writing disabled) breaks the reprojection and smears or vibrates.
- The camera and depth come with an image rendered by [RenderScene]. Otherwise connect DepthMap and the scene camera to CameraReference.

AKA: TAA, temporal anti-aliasing, temporal supersampling

Tips:

- Judge the result in motion — a still comparison flatters the aliased original, whose extra "sharpness" is partly false detail.
- Thin sub-pixel lines and content that intentionally flickers every frame cannot be fully stabilized; render lines at least one pixel wide.
- After a hard camera cut, use Reset to clear the accumulated history for one frame.
- The source [RenderTarget] doesn't require MSAA.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D Required) | The rendered scene color to be anti-aliased. Must come from the same render pass and camera as DepthMap. |
| **DepthMap** (Texture2D) | The scene's depth buffer, used to reconstruct where each pixel was in the previous frame. All content must write depth, otherwise it smears or vibrates. |
| **CameraReference** (Object) | Reference output of the scene camera ([Camera] or [OrbitCamera]). Its matrices drive the reprojection of the previous frame. |
| **VelocityMap** (Texture2D) | — |
| **BlendFactor** (Single) | How much of the accumulated history is kept each frame. Higher values are smoother and more stable but react slower to changes; lower values are sharper but flicker more. Typical range: 0.85 … 0.93. |
| **NeighborhoodClamp** (Single) | Widens the color range the history is allowed to differ from the current frame. 0 is strict: crisp and ghost-free, but noisy details (speculars, thin lines) keep flickering. Higher values smooth such flickering at the risk of ghost trails behind moving content. |
| **MotionThreshold** (Single) | Screen-space motion (as a fraction of the image size) above which the history is discarded. A safety net for jumps and cuts that the reprojection can't follow — keep it high (0.1 or more) so it doesn't reduce quality during normal camera motion. |
| **DepthRejection** (Single) | World-space distance above which a surface is treated as newly revealed (disocclusion) and its history is rejected. Smaller values give harder, cleaner edges when objects move in front of each other; too small rejects history everywhere. Silhouettes against an empty background have a very large gap, so they stay aliased unless this is raised well above the far clip distance. |
| **Reset** (Boolean) | Discards the accumulated history for this frame. Trigger on hard camera cuts to avoid a brief smear. |
| **SampleCount** (Int32) | Length of the repeating sub-pixel jitter pattern (a Halton sequence). It does not affect rendering speed. 8 or 16 are typical; higher values distribute the samples more finely but take longer to converge. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

