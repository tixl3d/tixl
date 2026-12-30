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

## Step: Delete an active operator

**Action:** Delete the operator while the video is playing. Undo, select its output again and repeat several times.

**Expected:** TiXL stays open, playback continues, and the restored operator produces fresh results each time.
