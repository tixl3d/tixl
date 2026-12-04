# AdvancedFeedback2

*in [Lib.image.fx.feedback](README.md)*

An improved feedback effect that adjusts the feedback buffer in OKLab color space.

AKA: feedback, trails, echo, smear

See also: [FluidFeedback], [AdvancedFeedback], [AdvancedFeedback2], [AfterGlow2]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Command** (Command Required) | The 2D or 3D content rendered on top of the feedback buffer each frame. |
| **Displacement** (Single) | Displaces the feedback image each frame. |
| **BlurRadius** (Single) | — |
| **SampleDistance** (Single) | — |
| **Twist** (Single) | — |
| **Zoom** (Single) | Scales the feedback image each frame. Values slightly above 1 create a zoom-in trail. |
| **Rotate** (Single) | Rotates the feedback image each frame. |
| **Offset** (Vector2) | Moves the feedback image each frame. |
| **DisplaceOffset** (Single) | — |
| **ShiftHue** (Single) | — |
| **ShiftSaturation** (Single) | — |
| **ShiftBrightness** (Single) | — |
| **AmplifyEdges** (Single) | — |
| **LuminosityRange** (Vector2) | — |
| **ChromaRange** (Vector2) | — |
| **RangeClamping** (Single) | — |
| **TwirlNoise** (Single) | — |
| **TwirlNoiseScale** (Single) | — |
| **TwirlNoiseSpeed** (Single) | — |
| **AddBlurred** (Single) | — |
| **Reset** (Boolean) | Clears the feedback buffer. |
| **IsEnabled** (Boolean) | If disabled, the feedback buffer is not updated. |
| **BlurMethod** (Int32) | — |

## Outputs
| Name | Type |
|---|---|
| **ColorBuffer** | T3.Core.DataTypes.Texture2D |

