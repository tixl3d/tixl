# SampleTrack

*in [Lib.point.track](README.md)*

Reads the points of one frame from a track buffer, interpolated between frames.

The track buffer holds MarkerCount points per frame, one frame after another, as written by [TrackMarkers]. Frame may be fractional: position, confidence (F1), color and scale are blended between the two neighboring frames. A marker lost in either frame stays lost and is returned as a separator, and so is every marker for frames outside the track.

AKA: play track, read track, marker playback

See also: [TrackMarkers]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **TrackBuffer** (BufferWithViews Required) | Frame-major track points, e.g. the TrackBuffer of [TrackMarkers]. |
| **MarkerCount** (Int32 Required) | Number of markers per frame in TrackBuffer. |
| **Frame** (Single) | Frame to read, numbered like the FrameIndex of [TrackMarkers]. Fractional values interpolate. |
| **FirstFrame** (Int32) | Frame number of the track's first frame. Match the FirstFrame of [TrackMarkers]. |

## Outputs
| Name | Type |
|---|---|
| **Points** | T3.Core.DataTypes.BufferWithViews |

