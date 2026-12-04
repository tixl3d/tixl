# ActionCamera

*in [Lib.render.camera](README.md)*

Interactively flies a camera like in a game, starting from a connected reference camera.

The movement and rotation inputs are velocities: they are integrated over time each frame, so connecting them to a game controller, MIDI or keyboard input steers the camera continuously. A value of 0 stops the motion.

AKA: flythrough, walkthrough, fps, pov, navigation

See also: [BlendCameras], [Camera], [OrbitCamera]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **ReferenceCamera** (Object Required) | Reference output of a camera (e.g. [Camera]) that defines the starting point. Required. |
| **BlendToReferenceCamera** (Single) | Smoothly pulls the camera back towards the reference camera. 0 keeps the current flight position, 1 jumps to the reference. |
| **TriggerReset** (Boolean) | Jumps back to the reference camera. |
| **Speed** (Single) | Multiplier for Forward, Sideways, UpDown and Roll. |
| **Forward** (Single) | — |
| **Sideways** (Single) | Movement speed perpendicular to the view direction and the world up axis. |
| **UpDown** (Single) | Movement speed along the world up axis. |
| **RotationSpeed** (Single) | Multiplier for Yaw and Pitch. |
| **Yaw** (Single) | Rotation speed around the world y-axis. |
| **Pitch** (Single) | Rotation speed around the side axis. |
| **Roll** (Single) | Roll speed. The roll accumulates over time and does not affect the movement direction. |
| **FOV** (Single) | Rate of change of the field of view per second. The field of view is clamped to a valid range. |

## Outputs
| Name | Type |
|---|---|
| **Reference** | System.Object |

