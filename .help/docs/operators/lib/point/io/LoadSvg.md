# LoadSvg

*in [Lib.point.io](README.md)*

Loads an SVG file as a list of points so it can be rendered as points or lines.

The supported SVG feature set is basic, and depending on the exporting application, elements could be missing or not correctly represented. Unsupported features include masking, text, fills, effects and stroke styles like dashes. Each path contour is followed by a separator.

To draw the SVG, convert the list to a GPU point buffer with [UploadToGpu] and use [DrawLines].

See also: [PrepareSvgLineTransition], [LineTextPoints]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **FilePath** (String) | — |
| **Scale** (Single) | — |
| **CenterToBounds** (Boolean) | Centers the content around the origin. |
| **ScaleToBounds** (Boolean) | Scales the content so that its height becomes 2 units. |
| **ImportAs** (Int32) | Shape: only imports the shape selected with SelectSingleShape. |
| **ReduceFactor** (Single) | Controls how finely curves are flattened into points (0.001...1). Larger values create fewer points. |
| **SelectSingleShape** (Int32) | Index of the shape imported when ImportAs is set to Shape. |
| **Flattening** (Int32) | Adaptive places points depending on the curvature. EvenSpacing places points at regular distances. |

## Outputs
| Name | Type |
|---|---|
| **ResultList** | T3.Core.DataTypes.StructuredList |

