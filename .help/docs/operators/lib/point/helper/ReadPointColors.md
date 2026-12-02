# ReadPointColors

*in [Lib.point.helper](README.md)*

Reads back the `Color` attribute of a structured Point buffer from GPU to CPU as a `List<Vector4>`.

Designed for live LED-strip / WLED output: feeds the `Colors` input of [WLedSerialOutput] without the GPU-pipeline stall that [ReadPointsFromGpu] causes in continuous mode.

Default `Async = true` uses a 3-buffer rotation so reads do not block rendering. The data shown is 1-2 frames old, which is invisible for VJ visuals. Set `Async = false` if you need same-frame data and can tolerate the stall.

Reuses one internal `List<Vector4>`, so connecting this op into a per-frame chain is allocation-free after warmup.

AKA: pointcolors, readback, gpu-to-cpu, wled, led-strip, points

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **PointBuffer** (BufferWithViews) | GPU structured Point buffer to read from. |
| **StartIndex** (Int32) | First point index to read. Useful when only a slice of the buffer should drive the LEDs. |
| **MaxCount** (Int32) | Maximum number of points to read. Cap it to your LED count to keep readback cheap. |
| **Async** (Boolean) | When true (recommended), the readback uses a rotating staging buffer and does not stall the GPU pipeline. The output is 1-2 frames old. When false, blocks until the data is available - same-frame, but with a measurable hit on frame time. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Collections.Generic.List`1[System.Numerics.Vector4] |

