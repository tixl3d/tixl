# WLedSerialOutput

*in [Lib.io.serial](README.md)*

Drives a WLED-based LED strip or ring over USB serial using the Adalight protocol.

Takes a `Colors` list (e.g. from a [ColorList] or gradient op) and writes one frame per Update at the given `BaudRate` (115200 is the WLED default). Adalight framing and per-pixel color-order conversion are handled internally.

Tips:
- Set `LedCount` to -1 to use the size of the `Colors` list. Otherwise the colors are mapped to `LedCount` LEDs using `MapMode` (Stretch = nearest-neighbor scaling, Repeat = tile).
- `ColorOrder` must match the `LED Type / Color Order` saved in your WLED config (most WS281x rings are GRB).
- Brightness multiplies all channels in the float domain; saves wiring a separate scale op.
- The op auto-reconnects (every 2s) when the cable is unplugged and replugged. Status is reported via the warning-icon next to the op.
- For first-time WLED setup (LED count, data pin, AP mode), use the WLED web UI before connecting this op.

AKA: wled, adalight, led, neopixel, ws2812, ring, strip

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Colors** (List`1) | List of RGBA colors (one per LED, or fewer if `LedCount` is set and `MapMode` is Stretch/Repeat). Alpha is ignored. |
| **LedCount** (Int32) | Number of LEDs to drive. Set to -1 to use the size of the `Colors` list. Otherwise colors are mapped to this count via `MapMode`. |
| **MapMode** (Int32) | How to map the `Colors` list onto `LedCount` LEDs:<br/>- Stretch: spread the source colors evenly across all LEDs (nearest-neighbor).<br/>- Repeat: tile the source pattern.<br/>- Lerp: linearly interpolate between adjacent source colors so the strip is a smooth gradient. |
| **ColorOrder** (Int32) | Per-pixel byte order on the wire. Must match the `Color Order` saved in your WLED config. Most WS2812 / WS281x parts are GRB. |
| **Brightness** (Single) | Multiplied into each color channel (0..1) before quantization to bytes. Useful as a master dimmer without rescaling the upstream `Colors`. |
| **PortName** (String) | The COM port the WLED device is on, e.g. 'COM3'. The dropdown lists detected serial devices. |
| **BaudRate** (Int32) | Serial baud rate. WLED default is 115200; raise it only if the WLED config explicitly sets a higher rate. |
| **Sending** (Boolean) | While true, the op holds the serial port open and pushes a frame on every Update; auto-recovers if the cable is unplugged. Toggle off to release the port for other tools. |
| **Reconnect** (Boolean) | Trigger button: forces the connection to be torn down and reopened on the next frame. Useful when the link is wedged but `Sending` is still true. Auto-resets to false after firing. |
| **LogMessages** (Boolean) | Diagnostic toggle. When true, the op logs serial-write durations above 0.5 ms (both main-thread WriteBytes and background writer-thread _serialPort.Write). Leave off in normal use - the per-frame log calls are not free. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Command |
| **IsConnected** | System.Boolean |

