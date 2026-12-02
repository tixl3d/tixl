# SlidingHistory

*in [Lib.image.generate.misc](README.md)*

Builds an image over time by appending one line of the input texture per frame and shifting the older lines away.

This can be used to draw a history graph or waveform of a changing value or image.

AKA: history, scroll, trail, spectrogram

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Texture2d** (Texture2D Required) | — |
| **HistoryLength** (Int32) | Number of lines (pixels) kept in the history. |
| **IsEnabled** (Boolean) | — |
| **ResetTrigger** (Boolean) | Clears the history. |
| **Direction** (Int32) | Direction in which the history moves. |
| **SourceSlice** (Single) | Position of the line read from the input texture, from 0 to 1. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

