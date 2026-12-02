# AdvancedFeedback

*in [Lib.image.fx.feedback](README.md)*

A more versatile but harder to control version of [FluidFeedback] that also amplifies edges and shifts colors of the feedback buffer each frame.

It keeps the feedback buffer within a meaningful value range, avoiding images that drift to black or overly bright values.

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
| **SampleRadius** (Single) | Distance in pixels used for the edge and range detection. |
| **Twist** (Single) | — |
| **Zoom** (Single) | Scales the feedback image each frame. Values slightly above 1 create a zoom-in trail. |
| **Rotate** (Single) | Rotates the feedback image each frame. |
| **Offset** (Vector2) | Moves the feedback image each frame. |
| **DisplaceOffset** (Single) | — |
| **ShiftHue** (Single) | — |
| **ShiftSaturation** (Single) | — |
| **ShiftBrightness** (Single) | — |
| **LimitBrights** (Single) | Darkens very bright areas of the feedback buffer to keep it stable. |
| **AmplifyEdges** (Single) | Adds the color difference to neighboring pixels each frame. |
| **Reset** (Boolean) | Clears the feedback buffer. |
| **IsEnabled** (Boolean) | If disabled, the feedback buffer is not updated. |

## Outputs
| Name | Type |
|---|---|
| **ColorBuffer** | T3.Core.DataTypes.Texture2D |

