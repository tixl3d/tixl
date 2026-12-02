# RenderWithMotionBlur

*in [Lib.image.use](README.md)*

Renders the incoming graph several times per frame with slightly offset local time and averages the results to create motion blur.

Its main purpose is to increase the quality of rendered image sequences or videos. Depending on the complexity of the graph, this can be very slow. [HasTimeChanged] with Mode AdvancedWithMotionBlur can trigger updates only for the first pass, which is useful for simulations or feedback effects.

AKA: motionblur, shutter, accumulation

Tips:
- When rendering videos or sequences, the sample count can be overridden.

See also: [MotionBlur], [DepthOfField]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Texture** (Texture2D Required) | — |
| **Passes** (Int32) | Controls the fidelity of the effect.<br/>Higher numbers create smoother results at the cost of rendering speed. |
| **Strength** (Single) | Strength of the blur, i.e. the time range covered by the passes.<br/><br/>Tips:<br/>- For precise adjustment, reduce Passes to 2 to make the strength clearly visible. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

