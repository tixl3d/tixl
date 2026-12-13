---
id: spout-vulkan
title: Spout input and output on Vulkan
added: 2026-12-13
added-in-version: 4.5
scope: io-video
tags: [windows, essential, user]
prerequisites:
  - TiXL runs on Windows with the Vulkan renderer (the default).
  - A second Spout application is installed, e.g. the Spout demo sender and receiver from the Spout download, or OBS Studio with the Spout plugin.
  - An empty project is open.
related-help:
  - ../.help/docs/install/PlatformSupport.md
---

End-to-end check of `[SpoutOutput]` and `[SpoutInput]` while TiXL renders with Vulkan. Spout shares
Direct3D textures, so on Vulkan both operators go through a separate path. The last step repeats the
check on Direct3D 11.

## Step: Sending and receiving inside TiXL

**Action:**
Add any animated image, e.g. `[FluidFeedback]` or a `[RenderTarget]` behind a spinning mesh, and connect it
to a `[SpoutOutput]`. Set its *SenderName* to `TixlTest`. Add a `[SpoutInput]` with *ReceiverName*
`TixlTest`. Connect both to a `[Blend]` and show the `[Blend]` in the Output Window.

**Expected:**
- The Output Window shows the animated image, with correct colors and not flipped.
- The *UpdateCount* output of `[SpoutInput]` counts up every frame.
- The log shows no warning or error from Spout.

## Step: Sending to another application

**Action:**
With the graph from the first step still running, open the second Spout application and select the sender
`TixlTest`.

**Expected:**
- `TixlTest` is offered in the application's list of senders.
- The application shows the TiXL image, moving smoothly, with correct colors.
- Its reported size matches the texture connected to `[SpoutOutput]`.

## Step: Receiving from another application

**Action:**
Start a sender in the second application, e.g. the Spout demo sender. In TiXL, set the *ReceiverName* of
`[SpoutInput]` to that sender's name and show `[SpoutInput]` in the Output Window.

**Expected:**
- The Output Window shows the other application's image, moving, with correct colors.
- Closing the sender leaves TiXL running, without an exception in the log.
- Starting the sender again brings the image back.

## Step: Changing the resolution while sending

**Action:**
Put a `[RenderTarget]` in front of `[SpoutOutput]` and change its *Resolution* while a receiver is
connected.

**Expected:**
- The receiver follows to the new size within a few frames.
- TiXL keeps running and the log shows no error.

## Step: Reporting a texture format that cannot be sent

**Action:**
Set the *TextureFormat* of the `[RenderTarget]` in front of `[SpoutOutput]` to `R32G32B32A32_Float`.

**Expected:**
- The log shows one warning that this format cannot be sent on Vulkan.
- `[SpoutOutput]` still passes the image through to its own output.
- Switching back to `R8G8B8A8_UNorm` makes the receiver show the image again.

## Step: The same on Direct3D 11

**Action:**
Close TiXL and start it with the environment variable `TIXL_BACKEND=d3d11`. Repeat the first two steps.

**Expected:**
- Both steps behave as on Vulkan.
