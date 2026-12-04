# PlayVideo

*in [Lib.io.video](README.md)*

Plays a video file as a texture, decoded with FFmpeg.

The playback time follows the timeline. Connect [OverrideTimeInSecs] to offset or scrub the video independently, and enable Loop to repeat past the end (otherwise it holds on the last frame). The Duration output reports the clip length in seconds, and HasCompleted turns on once non-looping playback passes the end.

Optimize For selects the decode strategy. Fast Seeking (the default) decodes in software and keeps a frame cache, so scrubbing back and forth and looping stay snappy and HD playback is smooth. Playback Performance decodes on the GPU with no read-back for the smoothest playback of large or 4K footage, at the cost of slower random seeks. Both fall back to software automatically when the codec or GPU profile is unsupported.

Also see [PlayVideoClip] for placing a video as a timeline clip.

The video's audio track plays too, at Volume. AudioReference exposes it to the audio graph: wire it into an [AudioBus], directly or through a [CombineAudio], to apply group volume, effect inserts and ducking — or leave it unwired and the sound simply plays. Sound follows the picture, so an operator nothing draws stays silent, and Volume 0 skips decoding the audio altogether.

AKA: video, movie, footage, mp4, mkv

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Path** (String) | Path to the video file. |
| **Volume** (Single) | Volume of the video's own sound track.<br/><br/>At 0 the audio track isn't decoded at all, so a video used purely as a texture costs nothing. |
| **ResyncThreshold** (Single) | No longer used — timing is frame-exact now. Kept for compatibility with older projects. |
| **OverrideTimeInSecs** (Single) | When connected, overrides the playback time with a custom time in seconds — e.g. to offset, scrub or drive the video procedurally. When not connected, the video follows the timeline. |
| **Loop** (Boolean) | Repeats the video endlessly. When off, playback holds on the last frame after the video ends. |
| **IsPreciseAtPlayback** (Boolean) | No longer used — playback is frame-exact by default. Kept for compatibility with older projects. |
| **OptimizeFor** (Int32) | Selects the decode strategy:<br/><br/>Fast Seeking (default): decodes on the CPU and caches recent frames in RAM. Scrubbing back, looping and reverse playback are instant, and the GPU stays free for rendering. Higher CPU load on large frames.<br/><br/>Playback Performance: decodes on the GPU (D3D11VA) and keeps the frames there — the decoded surface is converted straight to the output texture by a compute shader, with no GPU→CPU read-back (zero-copy). Smoothest playback for large / 4K long-GOP footage, but random seeks re-decode from the previous keyframe. Automatically falls back to software decode when the codec has no GPU decoder (e.g. ProRes, HAP) or the driver rejects it. |

## Outputs
| Name | Type |
|---|---|
| **Texture** | T3.Core.DataTypes.Texture2D |
| **Duration** | System.Single |
| **HasCompleted** | System.Boolean |
| **FrameIndex** | System.Int32 |
| **AudioReference** | T3.Core.DataTypes.AudioGraphNode |

