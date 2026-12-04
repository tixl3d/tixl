# PlotValueCurve

*in [Lib.render.gizmo](README.md)*

Plots the recent history of a value as a curve with a label in the output.

This can be useful for debugging values in exported executables. While using the editor, [KeepFloatValues] or pinning a value operator to the output window might be more convenient.

AKA: graph, plot, scope, oscilloscope, debug

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Value** (Single Required) | — |
| **Color** (Vector4) | — |
| **RangeMin** (Single) | Value that is drawn at the bottom of the view. |
| **RangeMax** (Single) | Value that is drawn at the top of the view. |
| **Reset** (Boolean) | Clears the recorded history. |
| **BufferLength** (Int32) | Number of recorded frames shown in the curve. |
| **Label** (String) | Text shown in front of the current value. |
| **DisplayLabel** (Boolean) | Shows the label and the current value as text. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

