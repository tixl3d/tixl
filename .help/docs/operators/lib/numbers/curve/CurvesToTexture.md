# CurvesToTexture

*in [Lib.numbers.curve](README.md)*

Samples one or more curves into a float texture that shaders can read as lookup tables.

Each connected curve is sampled at SampleSize evenly spaced positions from 0 to 1. With Horizontal direction, every curve becomes one row of pixels; with Vertical, one column.

Tips:
- Hold Shift for snapping in the curve editor. Press F to extend the view to the selection.

See also: [SampleCurve], [ValuesToTexture]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Curves** (Curve) | — |
| **ExportGrayScale** (Boolean) | Off: single-channel R32 float texture. On: RGBA32 float texture with the value in RGB and alpha 1. |
| **SampleSize** (Int32) | Number of samples per curve (texture width or height), clamped to 1 to 16384. |
| **Direction** (Int32) | Horizontal: one row per curve. Vertical: one column per curve. |

## Outputs
| Name | Type |
|---|---|
| **CurveTexture** | T3.Core.DataTypes.Texture2D |

