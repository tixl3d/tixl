# FluidFeedback

*in [Lib.image.fx.feedback](README.md)*

Renders the connected content into a feedback buffer that is transformed, displaced and blurred each frame, creating fluid-like trails.

AKA: feedback, trails, echo, smear

See also: [FluidFeedback], [AdvancedFeedback], [AdvancedFeedback2], [AfterGlow2]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Command** (Command Required) | The 2D or 3D content rendered on top of the feedback buffer each frame. |
| **Displacement** (Single) | Displaces the feedback image each frame. |
| **Shade** (Single) | — |
| **BlurRadius** (Single) | Blurs the feedback buffer each frame. |
| **SampleDistance** (Single) | Currently ignored. |
| **Twist** (Single) | — |
| **Zoom** (Single) | Scales the feedback image each frame. Values slightly above 1 create a zoom-in trail. |
| **Rotate** (Single) | Rotates the feedback image each frame. |
| **Offset** (Vector2) | Moves the feedback image each frame. |
| **DisplaceOffset** (Single) | — |
| **Reset** (Boolean) | Clears the feedback buffer. |
| **IsEnabled** (Boolean) | If disabled, the feedback buffer is not updated. |

## Outputs
| Name | Type |
|---|---|
| **ColorBuffer** | T3.Core.DataTypes.Texture2D |

