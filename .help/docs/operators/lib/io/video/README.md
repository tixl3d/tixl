# Lib.io.video

## Sub-namespaces

- [Lib.io.video.mediapipe](mediapipe/README.md)

## Operators

- [**CameraCalibrator**](CameraCalibrator.md) — Calibrates a camera to determine its intrinsic parameters (like focal length and lens distortion) and to remove distortion from the video feed.
- [**NdiInput**](NdiInput.md) — NDI live video input
- [**NdiOutput**](NdiOutput.md) — NDI live video output. R8G8B8A8_UNorm texture format or R8G8B8A8_Typeless is required for output. You can adjust the render format by using a ConvertFormat op or [RenderTarget] like in this example: [TorusMesh]->[DrawMesh]->[RenderTarget]->[SpoutOutput].
- [**PlayVideo**](PlayVideo.md) — Plays a video file as a texture, decoded with FFmpeg.
- [**ScreenCapture**](ScreenCapture.md) — Loads and renders the content of the entire screen, similar to screen capturing software like OBS (Open Broadcaster Software).
- [**SpoutInput**](SpoutInput.md) — Spout live video input
- [**SpoutOutput**](SpoutOutput.md) — Spout live video output. We recommend using the R8G8B8A8_UNorm texture format for output. You can adjust the render format by using a [RenderTarget] like in this example: [TorusMesh]->[DrawMesh]->[RenderTarget]->[SpoutOutput].
- [**StabilizeVideo**](StabilizeVideo.md) — An experimental setup that uses [MarkerTracking] to stabilize videos.
- [**SwiftCamDevice**](SwiftCamDevice.md) — Captures live video from a Swift Imaging scientific USB camera via the vendor SDK.
- [**VideoClip**](VideoClip.md) — Plays a video file as a clip on the timeline, decoded with FFmpeg.
- [**VideoClipPlayer**](VideoClipPlayer.md) — Manages the playback and rendering of [VideoClip]s into a Texture.
- [**VideoStreamInput**](VideoStreamInput.md) — Receives a video stream from a network source.
- [**WebcamInput**](WebcamInput.md) — Captures live video from a connected device like a webcam or capture card.

---

*Auto-generated from the operator library.*
