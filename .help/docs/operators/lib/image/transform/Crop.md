# Crop

*in [Lib.image.transform](README.md)*

Crops an image or adds a frame around it.

Negative values remove pixels at the edges; positive values add padding filled with PaddingColor. The output resolution changes accordingly.

AKA: resize, frame, border, passepartout, trim

See also: [TransformImage]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Texture2d** (Texture2D Required) | — |
| **LeftRight** (Int2) | Pixels added (positive) or removed (negative) at the left and right edges. |
| **TopBottom** (Int2) | Pixels added (positive) or removed (negative) at the top and bottom edges. |
| **PaddingColor** (Vector4) | Color of the added padding. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

