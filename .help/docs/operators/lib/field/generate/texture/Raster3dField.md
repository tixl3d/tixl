# Raster3dField

*in [Lib.field.generate.texture](README.md)*

Generates a 3D grid pattern as a color field.

Space is divided into cells of the given Scale. Each cell gets a cube of ColorB with the size LineWidth (relative to the cell), the rest of the cell is ColorA, which forms the grid lines. Connect it to the ColorField of [SetSDFMaterial] or to the FragmentField input of [DrawMesh].

See also: [SubDivPattern3d]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **ColorA** (Vector4) | Color of the grid lines. |
| **ColorB** (Vector4) | Color of the cell interiors. |
| **Offset** (Vector3) | Offset of the grid in cell units. |
| **Scale** (Vector3) | Size of the grid cells in world units. |
| **LineWidth** (Single) | Size of the ColorB cube relative to the cell. 1 fills the whole cell, smaller values make the ColorA lines thicker. |
| **Feather** (Single) | Softness of the transition. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

