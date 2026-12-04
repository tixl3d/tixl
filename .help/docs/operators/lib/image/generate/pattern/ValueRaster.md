# ValueRaster

*in [Lib.image.generate.pattern](README.md)*

Draws a graph-paper grid of major and minor lines for a given value range that adapts its spacing in decades (powers of ten).

Useful as a background for plotting values. Lines around the horizontal zero line are emphasized and tinted.

AKA: grid, graph, axis, scale

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D) | — |
| **Color** (Vector4) | — |
| **Background** (Vector4) | — |
| **MixOriginal** (Single) | Amount of the connected Image's alpha kept behind the grid. |
| **Resolution** (Int2) | — |
| **RangeX** (Vector2) | Value range shown from the left to the right edge. |
| **RangeY** (Vector2) | Value range shown from the bottom to the top edge. |
| **MajorLineWidth** (Single) | Line width in pixels of the decade lines. |
| **MinorLineWidth** (Single) | Line width in pixels of the subdivision lines. They fade out when they get too dense. |
| **Density** (Vector2) | Minimum pixel distance between grid lines. Larger values give fewer lines. |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

