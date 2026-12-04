# ReadPointsFromGpu

*in [Lib.point.helper](README.md)*

Fetches a point list from GPU to CPU. This can be useful for later exporting to a file (e.g., with [ExportPointList]).

AKA: PointsToCPU, readback, cpu points

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **PointBuffer** (BufferWithViews) | — |
| **TriggerUpdate** (Boolean) | Reads the buffer once. |
| **UpdateContinuously** (Boolean) | Reads the buffer on every update. When disabled, data is only fetched when TriggerUpdate is used or the buffer size changes. |
| **StartIndex** (Int32) | Index of the first point to read. |
| **MaxCount** (Int32) | Maximum number of points to read. 0 reads all points.<br/><br/>Reading large buffers can critically slow down the user interface. For most diagnostic purposes, limit this count to a reasonable number. |
| **Async** (Boolean) | When true, readback uses a 3-buffer rotation and does not block rendering. The data is 1-2 frames old. When false (default), the readback is synchronous - same-frame data, but the GPU pipeline stalls each Update. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.StructuredList |

