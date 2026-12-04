# StepperSerialOutput

*in [Lib.io.serial](README.md)*

Streams per-axis stepper velocities to an ESP32 over USB serial.

Sends a compact "Stp" packet every Update carrying three signed velocities (deg/s at the motor shaft), matching the stepper channel of the FastLight firmware that drives 28BYJ-48 motors on ULN2003 boards. Shares one COM port with [WLedSerialOutput]: LED frames and motor packets interleave on the same wire.

Velocities are setpoints, not move targets - each motor runs at the last commanded speed until a new packet arrives. The firmware stops all motors if packets stop for ~250ms, so a hung host or unplugged cable can't leave the stage drifting.

Tips:
- Speeds are in degrees/second at the motor shaft, converted to step timing via `StepsPerRevolution` (28BYJ-48 half-step ~= 4096). The rubber-band pulley ratio is not modeled here; account for it upstream if you want knob-referenced speeds.
- `MaxSpeed` clamps each axis (deg/s) to keep commands inside the motor's reliable range; the 28BYJ-48 stalls past roughly 50-60 deg/s at 5V.
- Sign selects direction. Feed a SpaceMouse / slider axis through a [Remap] with a deadzone for jog-style control.
- The op auto-reconnects (every 2s) when the cable is unplugged and replugged. Status shows on the warning-icon next to the op.

AKA: stepper, motor, 28byj-48, uln2003, microscope, jog

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **SpeedX** (Single) | Velocity of motor 0 in degrees/second at the motor shaft. Sign sets direction. |
| **SpeedY** (Single) | Velocity of motor 1 in degrees/second at the motor shaft. Sign sets direction. |
| **SpeedZ** (Single) | Velocity of motor 2 in degrees/second at the motor shaft. Sign sets direction. |
| **StepsPerRevolution** (Int32) | Steps per full output revolution, used to convert deg/s to step timing. 28BYJ-48 in half-step mode is ~4096 (its gearbox is ~1:63.7, so the true value is ~4076; 4096 is close enough for open-loop jogging). |
| **MaxSpeed** (Single) | Clamps the magnitude of each axis (deg/s) before sending. Keeps commands inside the motor's reliable range - the 28BYJ-48 stalls past roughly 50-60 deg/s at 5V. |
| **PortName** (String) | The COM port the ESP32 is on, e.g. 'COM3'. The dropdown lists detected serial devices. |
| **BaudRate** (Int32) | Serial baud rate. Must match the firmware (FastLight default is 115200). |
| **Sending** (Boolean) | While true, the op holds the serial port open and pushes a velocity packet on every Update; auto-recovers if the cable is unplugged. Toggle off to release the port; the firmware watchdog then stops the motors. |
| **Reconnect** (Boolean) | Trigger button: forces the connection to be torn down and reopened on the next frame. Useful when the link is wedged but `Sending` is still true. Auto-resets to false after firing. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Command |
| **IsConnected** | System.Boolean |

