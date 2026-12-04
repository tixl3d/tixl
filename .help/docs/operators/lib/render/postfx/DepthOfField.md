# DepthOfField

*in [Lib.render.postfx](README.md)*

Blurs a rendered image depending on the distance to a focus plane, simulating the depth of field of a camera lens.

It requires the color and depth buffer of the same [RenderTarget].

AKA: dof, bokeh, focus, defocus, lensblur

Tips:
- Use a [Locator] and its DistanceToCamera output for a visible focus target.
- Temporarily increase Amount to make it easier to see which areas are in focus.

See also: [MotionBlur], [ChromaticAbberation], [Glow], [Grain], [Blur]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **TextureBuffer** (Texture2D Required) | Color buffer of the rendered scene, e.g. from [RenderTarget]. |
| **DepthBuffer** (Texture2D Required) | Depth buffer of the same [RenderTarget]. |
| **Amount** (Single) | Controls the intensity of the blur.<br/><br/>Areas that are further away from the focus point are proportionally more blurred. |
| **FocusDistance** (Single) | Distance from the camera that stays sharp. |
| **MaxSamples** (Int32) | Controls the fidelity of the effect.<br/>Higher numbers create smoother results at the cost of rendering speed. |
| **NearFarRange** (Vector2) | Near and far clip planes used to linearize the depth buffer. Should match the clip planes of the camera. |

## Outputs
| Name | Type |
|---|---|
| **TextureOut** | T3.Core.DataTypes.Texture2D |

