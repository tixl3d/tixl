# GetRenderPassState

*in [Lib.flow.context](README.md)*

Reads a value of the render pass the graph is evaluated in.

Ops that render a pass, like [RenderTarget], set these values for everything drawn inside them. Booleans are returned as 0 or 1, so the result can drive a [PickBuffer] or [Switch] directly.

VelocityRequested: 1 if the surrounding [RenderTarget] renders a velocity buffer. Draw ops use it to keep the history needed for motion vectors only when they are used.
RepeatPass: index of the current motion blur subframe ([RepeatFrame]); 0 for the frame itself.
CubeFace: face rendered by [RenderToCubeMap], 0–5.
IsShadowPass: 1 while [SetShadow] renders its shadow map.
SubframeCount: number of subframes [RepeatFrame] renders, e.g. for weighting their accumulation; 0 outside.

See also: [RenderTarget], [GetIntVar]

## Outputs
| Name | Type |
|---|---|
| **Value** | System.Int32 |

