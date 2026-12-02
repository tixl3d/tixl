# FraserGrid

*in [Lib.image.generate.pattern](README.md)*

Generates the pattern of the Fraser spiral illusion: rows of tilted shapes on a grid that make concentric circles appear as a spiral.

Originally programmed for [WorksForEverybody]. The RGB channels of a connected Image can modulate bar width, shape size and line ratio.

AKA: illusion, optical, fraser

See also: [ZollnerPattern], [Raster], [CheckerBoard], [SinForm]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D) | — |
| **Fill** (Vector4) | — |
| **FillB** (Vector4) | — |
| **Background** (Vector4) | — |
| **Feather** (Single) | — |
| **Size** (Vector2) | — |
| **Offset** (Vector2) | — |
| **Scale** (Single) | — |
| **Rotate** (Single) | — |
| **RotateShapes** (Single) | — |
| **ShapeSize** (Single) | — |
| **BarWidth** (Single) | — |
| **BorderWidth** (Single) | — |
| **RowSwift** (Single) | — |
| **RAffects_BarWidth** (Single) | — |
| **GAffects_ShapeSize** (Single) | — |
| **BAffects_LineRatio** (Single) | — |
| **Resolution** (Int2) | — |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

