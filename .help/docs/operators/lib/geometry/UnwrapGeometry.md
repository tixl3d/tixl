# UnwrapGeometry

*in [Lib.geometry](README.md)*

Generates UV coordinates by splitting the polygons of a Geometry into charts at sharp angles and unfolding each chart flat. Curve primitives pass through unchanged.

Faces join a chart while their normal stays within AngleThreshold of the chart's seed face, so bevel strips and other smooth regions stay together and hard edges split into separate islands. Each chart is unfolded by laying its faces flat across their shared edges, then all islands are scaled uniformly and packed into 0..1.

In Text mode, the IsSide attribute from [ExtrudeCurves] separates flat caps from walls and bevels. The UV space is split into three horizontal bands: back-facing caps on top, front-facing caps in the middle, walls and bevels at the bottom. The cap groups keep their text layout, so the middle band reads like the original text while the top band shows it mirrored from behind. Each side loop is cut at a single edge and unrolled into a vertical stripe in the bottom band.

Existing UVs in the target channel are replaced; the other channel is preserved.

AKA: UV Unwrap, Atlas, Lightmap UVs

Tips: For hard-surface models, 45-60 degrees usually keeps faces and their bevels together without flattening rounded corners. Lower AngleThreshold to split curved regions into flatter islands. Increase Padding if islands bleed into each other at their borders. Very curved charts can fold over themselves; split them with a lower threshold.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Geometry** (Geometry Required) | — |
| **Mode** (Int32) | Default unfolds every face the same way. Text splits the UV space into three bands: back caps on top, front caps in the middle, and one vertical side stripe per loop at the bottom, using the IsSide attribute. |
| **AngleThreshold** (Single) | Maximum angle in degrees between the normals of faces that share a chart. Lower values create more, flatter islands; higher values keep curved regions together. |
| **Padding** (Single) | Gap between packed UV islands, in UV units. Prevents texture bleeding at island borders. |
| **ToTexCoord2** (Boolean) | Writes the generated UVs to TexCoord2 and keeps the existing TexCoord. |
| **Async** (Boolean) | Computes the unwrap on a background thread. The previous result stays visible until the new one is ready. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Geometry |
| **HasChanged** | System.Boolean |

