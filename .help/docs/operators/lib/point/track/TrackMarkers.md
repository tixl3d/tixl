# TrackMarkers

*in [Lib.point.track](README.md)*

Tracks hand-placed image features through a video and records one point per marker and frame.

Place SeedPoints on distinctive spots (knots, holes, corners) of the image on SeedFrame. Positions are in video space: centered, y up, y from -1 to 1 over the image height and x from -aspect to aspect. A [Layer2d] with Scale Mode FitHeight and Scale 1 shows the video in that same space. Connect FrameIndex from [PlayVideo]. Tracking starts once the video reaches SeedFrame and then follows each feature from frame to frame with pyramidal Lucas-Kanade on a small patch around it.

TrackBuffer holds MarkerCount points per frame for FrameCount frames, one frame after another. It doubles as a cache: frames that were tracked already are read back when scrubbing, and scrubbing backward tracks backward. In each point F1 is the confidence (the correlation with the patch from SeedFrame) and F2 the marker index. A marker whose confidence drops below MinConfidence is lost and written as a separator. Points holds the current frame.

SeedQuality rates each seed in F1 and colors it from red to green. Low values mark flat areas and straight edges, which can only be followed across the edge but not along it. Seeds whose patch leaves the image are invalid.

A marker is also lost when tracking it back to the previous frame misses its start by more than MaxRoundTripError. Lost points keep their last searched position and confidence for diagnosis.

Moving a seed re-seeds only that marker the next time the video is on SeedFrame. Changing PatchSize, FirstFrame, FrameCount, SeedFrame or the number of seeds restarts the track.

With SeedMode Automatic, no seeds are needed: markers start on detected corners spread over the image on SeedFrame, and every marker that gets lost or leaves the image is replaced by a new one on the next newly tracked frame. Each marker has a unique id in F2, so a reused slot never joins two markers. SeedQuality is not written in this mode.

AKA: motion tracking, match move, feature tracking, KLT

Tips:
- Prefer corners and spots over edges, and check SeedQuality before tracking.
- Keep seeds away from the image border and from objects moving in front of the background.
- To check the result, draw Points with [DrawPoints] in the same transform as the video layer.

See also: [SampleTrack], [PlayVideo]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D Required) | The video frame to track in, e.g. from [PlayVideo]. |
| **FrameIndex** (Int32 Required) | Source frame number of Image, e.g. the FrameIndex output of [PlayVideo]. Tracking advances only when it changes. |
| **SeedPoints** (BufferWithViews) | One point per marker at its position on SeedFrame, in video space. |
| **SeedFrame** (Int32) | The frame on which SeedPoints were placed. Tracking starts there. |
| **FirstFrame** (Int32) | First frame of the tracked range. |
| **FrameCount** (Int32) | Number of frames in TrackBuffer. Frames outside the range are not tracked. |
| **PatchSize** (Int32) | Side length in pixels of the patch followed around each marker, rounded to an odd number. Larger patches are more stable, smaller ones follow fine detail. |
| **SearchRadius** (Single) | How far in pixels a feature may move between two frames. Larger values search more pyramid levels. |
| **MinConfidence** (Single) | Correlation with the seed patch below which a marker counts as lost. |
| **MaxRoundTripError** (Single) | How far in pixels tracking a marker back to the previous frame may miss its start before it counts as lost. Catches markers that get covered or slip along repeated texture. 0 turns the check off. |
| **SeedMode** (Int32) | Manual tracks the markers in SeedPoints. Automatic starts markers on detected corners and replaces every marker that gets lost or leaves the image, for footage where the view keeps changing. |
| **PoolSize** (Int32) | Number of markers kept alive in Automatic mode. |
| **Reset** (Boolean) | Clears the track. It starts again when the video reaches SeedFrame. |
| **IsEnabled** (Boolean) | Pauses tracking and keeps the recorded track. |

## Outputs
| Name | Type |
|---|---|
| **Points** | T3.Core.DataTypes.BufferWithViews |
| **TrackBuffer** | T3.Core.DataTypes.BufferWithViews |
| **SeedQuality** | T3.Core.DataTypes.BufferWithViews |
| **MarkerCount** | System.Int32 |
| **TrackedFrameCount** | System.Int32 |
| **FirstFrameOutput** | System.Int32 |

