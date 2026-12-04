# SolveTrackTransform

*in [Lib.point.track](README.md)*

Solves the 2D transform that keeps tracked markers on their anchors and outputs it as a single point.

The point's position is the translation, its rotation the rotation around Z and its scale the uniform scale, so drawing the video as a quad at this point stabilizes or pins it. F1 holds the number of markers used. The solve runs on the GPU, so the result is exact for every frame without readback delay.

Anchors are the markers' positions on ReferenceFrame, placed by ReferencePosition, ReferenceRotation and ReferenceScale: on that frame the output equals the reference transform. Lock pins the features to their anchors. Smooth keeps the camera path, averaged over SmoothFrames frames on each side, and removes only the jitter around it; it needs the frames around the current one to be tracked already.

Each marker is weighted by its confidence. A FocusRadius above 0 also weights markers by their distance to FocusPoint, so the transform matches the motion at that spot and depth rather than an average over everything. RejectOutliers fades out markers that disagree with the others, such as markers at another depth or on a moving object. Frames that can't be solved keep the previous transform and report 0 markers.

AKA: stabilize, match move, pin, camera solve

Tips:
- To draw the video, use [DrawBillboards] with Orientation PointRotation, Use Point Scale on, Scale 100 and the video as texture: its quad then spans the image height from -1 to 1, the video space of [TrackMarkers].
- Set ReferenceFrame to the SeedFrame of [TrackMarkers].
- Put FocusPoint where the action happens, or connect it to a tracked marker.

See also: [TrackMarkers], [SampleTrack]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **TrackBuffer** (BufferWithViews Required) | Frame-major track points, e.g. the TrackBuffer of [TrackMarkers]. |
| **MarkerCount** (Int32 Required) | Number of markers per frame in TrackBuffer. |
| **FirstFrame** (Int32) | Frame number of the track's first frame. Match the FirstFrame of [TrackMarkers]. |
| **FrameIndex** (Int32 Required) | Frame to solve, e.g. the FrameIndex output of [PlayVideo]. |
| **ReferenceFrame** (Int32) | The frame whose marker positions become the anchors, usually the SeedFrame of [TrackMarkers]. |
| **ReferencePosition** (Vector2) | Where the video sits on ReferenceFrame. |
| **ReferenceRotation** (Single) | Rotation of the video in degrees on ReferenceFrame. |
| **ReferenceScale** (Single) | Scale of the video on ReferenceFrame. |
| **Mode** (Int32) | Lock pins the tracked features to their anchors. Smooth keeps the smoothed camera path and removes only the jitter. |
| **SmoothFrames** (Int32) | Frames on each side of the current one that Smooth averages over (up to 31). |
| **AllowRotation** (Boolean) | Solve rotation. Turn off to solve only translation and scale. |
| **AllowScale** (Boolean) | Solve uniform scale. Turn off for footage without zoom or forward motion. |
| **FocusPoint** (Vector2) | Video-space point where the transform should fit best. |
| **FocusRadius** (Single) | Falloff of the focus weighting in video space. 0 weights all markers equally. |
| **RejectOutliers** (Boolean) | Fades out markers that disagree with the others, e.g. at another depth or on a moving object. |

## Outputs
| Name | Type |
|---|---|
| **Transform** | T3.Core.DataTypes.BufferWithViews |

