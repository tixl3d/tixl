---
id: mediapipe-worker-lifecycle
title: Restarting MediaPipe Operators
scope: operators
tags: [regression]
added: 2026-12-30
added-in-version: 4.5
prerequisites:
  - Windows x64 with the MediaPipe extension installed.
  - A playing video showing a person facing the camera with both hands visible.
---

Run the steps for [FaceDetection], [FaceLandmarkDetection], [GestureRecognition], [HandLandmarkDetection], [ImageSegmentation], [ObjectDetection] and [PoseLandmarkDetection].

## Step: Restart tracking during playback

**Action:** Connect the video to the operator and view its count or mask output. Once tracking starts, change the maximum number of detections several times, or switch between the selfie models for [ImageSegmentation]. Toggle Enabled off and on repeatedly.

**Expected:** The editor stays responsive. The output clears when disabled. After re-enabling, the count or mask responds to the video with the last selected settings.

## Step: Change filters during playback

**Action:** With [FaceDetection], animate ConfidenceThreshold and MaxFaces. With [GestureRecognition], animate MinHandDetectionConfidence and MinHandPresenceConfidence while keeping MaxHands fixed.

**Expected:** Tracking continues to update while the controls move, without repeatedly resetting the output.

## Step: Clear a previous landmark preview

**Action:** Enable Debug on [FaceLandmarkDetection]. Once a face is marked, move it out of view without changing any settings. Bring it back, change MaxFaces, then disable the operator.

**Expected:** When the face leaves, FaceCount drops to zero, FaceData and Blendshapes empty, and PointBuffer and DebugTexture clear. Tracking resumes when the face returns. The old preview disappears on restart and remains absent while disabled.

## Step: Delete an active operator

**Action:** Delete the operator while the video is playing. Undo, select its output again and repeat several times.

**Expected:** TiXL stays open, playback continues, and the restored operator produces fresh results each time.
