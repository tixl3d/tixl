# VideoClip

*in [Lib.io.video](README.md)*

Plays a video file as a clip on the timeline, decoded with FFmpeg.

The clip's position on the timeline defines when the video plays; trimming and slipping the clip remaps its source range like in a video editor. A [VideoClipPlayer] composites all video clips of a composition — wired into its input or auto-collected — using each clip's Color and BlendMode, with lower layers drawn on top.

Optimize For selects the decode strategy: Fast Seeking (the default) decodes in software with a RAM frame cache for instant scrubbing; Playback Performance decodes zero-copy on the GPU for the smoothest playback of large or 4K footage.

Also see [PlayVideo] for timeline-independent playback.

The video's audio track plays too, at Volume. AudioReference exposes it to the audio graph: wire it into an [AudioBus], directly or through a [CombineAudio], to apply group volume, effect inserts and ducking — or leave it unwired and the sound simply plays. Sound follows the picture, so an operator nothing draws stays silent, and Volume 0 skips decoding the audio altogether.

AKA: video, movie, footage, clip, mp4, mkv

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Path** (String) | Path to the video file. |
| **Volume** (Single) | Volume of the video's own sound track.<br/><br/>At 0 the audio track isn't decoded at all, so a video used purely as a texture costs nothing. |
| **ResyncThreshold** (Single) | No longer used — timing is frame-exact now. Kept for compatibility with older projects. |
| **Color** (Vector4) | Tint and opacity used when a [VideoClipPlayer] composites this clip (alpha = opacity). |
| **BlendMode** (Int32) | Blend mode used when a [VideoClipPlayer] composites this clip over the layers below. |
| **OptimizeFor** (Int32) | Selects the decode strategy:<br/><br/>Fast Seeking (default): decodes on the CPU and caches recent frames in RAM. Scrubbing back, looping and reverse playback are instant, and the GPU stays free for rendering. Higher CPU load on large frames.<br/><br/>Playback Performance: decodes on the GPU (D3D11VA) and keeps the frames there — the decoded surface is converted straight to the output texture by a compute shader, with no GPU→CPU read-back (zero-copy). Smoothest playback for large / 4K long-GOP footage, but random seeks re-decode from the previous keyframe. Automatically falls back to software decode when the codec has no GPU decoder (e.g. ProRes, HAP) or the driver rejects it. |

## Outputs
| Name | Type |
|---|---|
| **Texture** | T3.Core.DataTypes.Texture2D |
| **AudioReference** | T3.Core.DataTypes.AudioGraphNode |

