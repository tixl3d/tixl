# SendToOutput

*in [Lib.render.output](README.md)*

Supplies a texture to the project's active output setup.

Routing lives in the setup, not on this op: the setup holds a content source standing 1:1 with this node, slices cut rectangles from it, and surfaces name the slice they show. So one render can be sliced across many surfaces without this op knowing about any of them.

This is a sink: it needs no output connection.

AKA: corner pin, perspective, map, warp, projector output, send, sink, slice, atlas

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Texture** (Texture2D Required) | — |
| **Update** (Boolean) | — |
| **Color** (Vector4) | — |
| **ResolutionFrom** (Int32) | Where the render size comes from. Surface Aspect: the proportions of the surface or region showing this content, at the height it would render at anyway (the Resolution Override's, or the output's when that is 0×0); it doesn't change while the surface is aligned, so feedback keeps running. Projected Surface: those proportions at a pixel per output pixel where the surface is projected densest, so nothing is upscaled; it follows the alignment and changes while points are moved. A [Layer2d] fills either without distortion. Output: the Resolution Override, or the size of the output this content is routed to when that is 0×0. For a render through the projector's own camera ([UseProjectorCam]), which fills the whole output. |
| **ResolutionOverride** (Int2) | Renders at exactly this size, whatever Resolution From says (except Projected Surface). 0×0 leaves the size to Resolution From. |
| **ResolutionFactor** (Single) | Scales a size this op works out on its own: the surface's size, or the output's size while Resolution Override is 0×0. 0.5 renders at half size for heavy content, 2 renders sharper fine text. A Resolution Override you type in is used exactly. |
| **ExposeToParents** (Boolean) | Makes this send visible to parent compositions when it sits inside a nested composition. |

