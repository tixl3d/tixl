# KeepPreviousPointBuffer

*in [Lib.point.usse](README.md)*

Keeps copies of a GPU buffer from the current and the previous update, for double buffering.

On every update while Keep is enabled, the input is copied into one of two internal buffers. BufferA returns the latest copy, BufferB the copy from the previous update. This allows comparing points between frames, e.g. to compute their motion as in [DrawMovingPoints].

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputBuffer** (BufferWithViews Required) | — |
| **Keep** (Boolean) | When disabled, both buffers are frozen. |

## Outputs
| Name | Type |
|---|---|
| **BufferA** | T3.Core.DataTypes.BufferWithViews |
| **BufferB** | T3.Core.DataTypes.BufferWithViews |

