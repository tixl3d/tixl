# StabilizeVideo

*in [Lib.io.video](README.md)*

An experimental setup that uses [MarkerTracking] to stabilize videos.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Path** (String) | — |
| **ReferenceFrame** (Int32) | — |
| **Reset** (Boolean) | Clears the track. It starts again when the video reaches SeedFrame. |
| **PoolSize** (Int32) | Number of markers kept alive in Automatic mode. |
| **FocusPoint** (Vector2) | Video-space point where the transform should fit best. |
| **FocusRadius** (Single) | Falloff of the focus weighting in video space. 0 weights all markers equally. |
| **AllowRotation** (Boolean) | Solve rotation. Turn off to solve only translation and scale. |
| **AllowScale** (Boolean) | Solve uniform scale. Turn off for footage without zoom or forward motion. |
| **Visibility** (GizmoVisibility) | Off = Never executed<br/>On = Always executed<br/>IfSelected = Executed while this operator or one of its parent operators is selected<br/>Inherit = Follows the gizmo toggle of the output window |
| **Color** (Vector4) | Selects a color which will be multiplied with the incoming image. |
| **ShowGrid** (Boolean) | — |
| **TrackingMask** (Texture2D) | Texture input for any 2D op.<br/>e.g. [RenderTarget], [LoadImage] etc. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

