# LoadObjAsPoints

*in [Lib.point.helper](README.md)*

Loads the vertices of an OBJ file as a CPU point list.

OBJ point clouds can be created with Blender or MeshLab and may contain vertex colors. Depending on Mode, the colors are written to the point color or to F1, and lines or wireframe edges can be loaded as line points with separators.

Tips:
- Draw imported line definitions as animated strokes with [LoadObjAsPoints] -> [PrepareSvgLineTransition] -> [UploadToGpu] -> [DrawLinesBuildup].

See also: [LoadObj]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Path** (String) | — |
| **Mode** (Int32) | What is loaded:<br/><br/>AllVertices: Not implemented.<br/>LinesVertices: The line elements of the file, separated by separators.<br/>Vertices_WithColor: All vertices with their color. The color is also written into the rotation, which some legacy operators use as RGBA.<br/>Vertices_ColorAsGrayScale: All vertices with their color converted to gray.<br/>Vertices_GrayscaleAsW: All vertices with the gray value written to F1.<br/>WireframeLines: The edges of all faces as lines. |
| **Sorting** (Int32) | Sorts the vertices along an axis before creating the points. |

## Outputs
| Name | Type |
|---|---|
| **Points** | T3.Core.DataTypes.StructuredList |

