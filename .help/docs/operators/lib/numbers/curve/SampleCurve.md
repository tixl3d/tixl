# SampleCurve

*in [Lib.numbers.curve](README.md)*

Samples an editable curve at position U and outputs the value.

The curve is edited directly in the operator's graph node or in the Parameter window, the same way as animation curves in the timeline. The curve itself is also available as an output, e.g. for [CurvesToTexture].

Tips:
- Click to select points, drag to move points and their tangents.
- Alt+click on the curve to add a point.
- Right-click for options like interpolation; right-drag to pan the view.
- The icon in the upper left corner opens the curve in a bigger window.
- Connect [AnimValue] to U to get an easily editable animated curve.
- Selecting and moving the operator in the graph is easiest by dragging the area to the left of the curve editor.

See also: [AnimValue], [Sin]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Curve** (Curve) | — |
| **U** (Single Relevant) | Position on the curve's horizontal axis at which it is sampled. |

## Outputs
| Name | Type |
|---|---|
| **Result** | System.Single |
| **CurveOutput** | T3.Core.DataTypes.Curve |

