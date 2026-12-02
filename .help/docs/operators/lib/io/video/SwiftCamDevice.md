# SwiftCamDevice

*in [Lib.io.video](README.md)*

Captures live video from a Swift Imaging scientific USB camera via the vendor SDK.

Delivers BGRA8 frames into a Texture2D using the SDK's pull-mode callback. Hardware ROI, exposure and gain control, automatic recovery from disconnects.

Requires the Swift Imaging SDK to be installed (provides swiftcam.dll at %LOCALAPPDATA%\TiXL\NativeDeps\). If the DLL is missing, the Status output explains how to install it. Trigger Reconnect after install.

AKA: swift, swiftcam, scientific camera, microscope camera

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Active** (Boolean) | Enables or disables the video capture. |
| **DeviceName** (String) | The Swift camera to use. The dropdown lists every Swift camera detected by the SDK. |
| **ResolutionIndex** (Int32) | Camera resolution preset (0 = full sensor; higher indices are typically binned/downsampled and run faster). Pick from the dropdown to see the actual dimensions per index. Changing this restarts the stream. |
| **AutoExposure** (Boolean) | When on, the camera adjusts exposure automatically based on scene brightness — the Exposure input below is ignored. When off, Exposure takes effect. |
| **Exposure** (Single) | Manual exposure time in milliseconds. Applied while streaming. Ignored when AutoExposure is on. Lower values give faster frame rates but darker images. Default 10 ms. |
| **AnalogGainFactor** (Single) | Analog gain factor (1.0 = unity, 5.0 = 5×). Prefer raising Exposure before reaching for gain. Maximum supported gain depends on the camera (often around 5×). |
| **RoiResolution** (Int2) | Hardware ROI crop dimensions in sensor pixels. (0, 0) disables ROI (full sensor). Snapped to multiples of 2 for Bayer alignment. Changes restart the stream with a 3-second cooldown to give the camera firmware time to settle.<br/><br/>Note: hardware ROI is unreliable on the Swiftcam_SC1003 (firmware 4.0.5) — even pre-start ROI fails with EVENT_ERROR. For live-performance ROI animation, prefer software cropping in TiXL after the texture output. |
| **RoiAlignment** (Vector2) | Where the ROI sits inside the sensor: (0,0) = centered, (-1,-1) = top-left, (1,1) = bottom-right. Each axis independent. Changes restart the stream (the camera SDK doesn't accept ROI changes mid-stream cleanly). |
| **LogMessages** (Boolean) | Enable verbose debug logging (per-frame events, every put_Option result). Off by default to keep the log readable. Errors and one-time lifecycle events are always logged. |
| **Reconnect** (Boolean) | Trigger to re-probe the SDK, rescan devices, and restart streaming. Useful after installing the SDK, replugging the camera, or recovering from a stuck state. |
| **HardReset** (Boolean) | Aggressive recovery — calls put_Option(OPTION_RESET_SENSOR) and put_Option(OPTION_FLUSH) on the camera, then a full Close + Open cycle. Use this when the camera is in a stuck state that plain Reconnect can't recover, before resorting to physically unplugging the USB cable. |

## Outputs
| Name | Type |
|---|---|
| **Texture** | T3.Core.DataTypes.Texture2D |
| **Resolution** | T3.Core.DataTypes.Vector.Int2 |
| **Status** | System.String |
| **UpdateCount** | System.Int32 |

