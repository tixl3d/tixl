# SubDivPattern3d

*in [Lib.field.generate.texture](README.md)*

Generates a pattern of randomly subdivided rectangles as a color field, similar to [SubdivisionStretch].

The pattern is computed from the X and Y coordinates only and projected along Z. Connect it to the ColorField of [SetSDFMaterial] or to the FragmentField input of [DrawMesh].

See also: [Raster3dField]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **GapColor** (Vector4) | — |
| **ColorA** (Vector4) | — |
| **ColorB** (Vector4) | — |
| **SplitPosition** (Single) | Relative position of each split. |
| **SplitVariation** (Single) | Random variation of the split position. |
| **Padding** (Single) | Width of the gaps between the rectangles. |
| **UseAspectForSplit** (Int32) | If 1, cells tend to be split along their longer side. |
| **MaxSubdivisions** (Int32) | Maximum number of splits per unit cell, clamped to 1..30. |
| **ColorMode** (Int32) | 0: random blend between ColorA and ColorB per rectangle. Other values: blend by subdivision depth. |
| **RandomSeed** (Int32) | — |
| **Threshold** (Single) | Probability of a cell to stop splitting early. Higher values give fewer, larger rectangles. |
| **Feather** (Single) | Softness of the gap edges. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

