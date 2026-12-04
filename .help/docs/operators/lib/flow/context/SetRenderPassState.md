# SetRenderPassState

*in [Lib.flow.context](README.md)*

Sets a value of the render pass for the ops evaluated inside it.

With SubGraph connected, the value applies to that subgraph and is restored afterwards. Without, it applies to everything evaluated later in this frame, like the [SetFloatVar] family. Read the values with [GetRenderPassState].

IsShadowPass: Value other than 0 marks a shadow map pass, as [SetShadow] does.
JitterOffset: sub-pixel camera offset in pixels (Offset), which cameras add to their projection; used by [TXAA].

See also: [GetRenderPassState], [RenderTarget]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **SubGraph** (Command) | — |
| **Select** (Int32) | Which value of the render pass to set. |
| **Value** (Single) | Value for numeric and on/off entries (IsShadowPass: other than 0 is on). |
| **Offset** (Vector2) | Value for JitterOffset, in pixels. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

