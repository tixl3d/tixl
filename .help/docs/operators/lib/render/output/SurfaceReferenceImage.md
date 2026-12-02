# SurfaceReferenceImage

*in [Lib.render.output](README.md)*

Outputs the straightened reference photo of an output-setup surface or region, cropped to it.

The wall as it really looks, put upright in the surface's own aspect: a design guide for placing content on it, such as a [Text] on a printed label. A region shows its part of the photo its traced surface was straightened on. The picture follows the setup: re-tracing or resizing the surface updates it.

Use it under the content while designing and mute it for the show, so the wall's photo isn't projected onto the wall. Tint or fade it with the Color of the [Layer2d] that draws it.

AKA: photo, reference, design guide, backdrop, wall picture

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Surface** (Guid) | The surface or region whose photo is shown. It, or a surface it belongs to, must be traced on a reference photo. |
| **Surround** (Single) | Photo kept around the surface, as a share of its size: 0 crops exactly to it, 0.5 adds half its width on each side. The surface then no longer fills the image. |
| **MaxSize** (Int32) | The longest side of the image in pixels. The photo is never upscaled beyond what it was traced at. |

## Outputs
| Name | Type |
|---|---|
| **Texture** | T3.Core.DataTypes.Texture2D |

