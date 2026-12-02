# RepeatFrame

*in [Lib.render.utils](README.md)*

Evaluates its subtree several times per frame at subframe times, for accumulating motion blur.

The subframes run in time order across the last part of the frame and end at the frame time. Ops that integrate over time ([Damp], [Spring], [Ease] and their variants, [OrbitCamera]) advance by each subframe's share of the frame, so damped motion is blurred too and keeps its speed at any pass count. Triggers and counters still fire once per frame.

See also: [RenderWithMotionBlur], [RepeatWithMotionBlur], [GetRenderPassState]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Command** (Command) | — |
| **Passes** (Int32) | Number of subframes. More passes give smoother blur and cost the subtree's render time each. |
| **Shutter** (Single) | Part of the last frame the subframes span: 1 covers the whole time since the previous frame, 0 renders all passes at the frame time. Limited to one frame. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

