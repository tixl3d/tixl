# DrawLinesBuildup

*in [Lib.point.draw](README.md)*

Draws a point buffer as lines that are only visible within a moving window, to animate strokes being drawn.

The F1 attribute of each point defines its progress along the stroke. Only the parts with F1 between TransitionProgress - VisibleRange and TransitionProgress are drawn, and the texture is stretched across this visible range. Use a texture that is transparent at both ends, e.g. from a [LinearGradient], for soft stroke tips.

Tips:
- [PrepareSvgLineTransition] writes suitable F1 values, e.g. [LoadSvg] -> [PrepareSvgLineTransition] -> [UploadToGpu] -> [DrawLinesBuildup].

See also: [DrawLines]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **GPoints** (BufferWithViews Required) | — |
| **Color** (Vector4) | — |
| **LineWidth** (Single) | — |
| **ShrinkWithDistance** (Single) | 0 keeps a constant width on screen, 1 makes lines thinner with distance like regular geometry. |
| **TransitionProgress** (Single) | Position of the head of the visible window, in units of the F1 attribute. |
| **VisibleRange** (Single) | Length of the visible window, in units of the F1 attribute. |
| **Texture_** (Texture2D) | — |
| **EnableTest** (Boolean) | Hides lines behind other geometry. |
| **EnableDepthWrite** (Boolean) | Writes the lines to the depth buffer so they can hide geometry drawn later. |
| **BlendMod** (Int32) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

