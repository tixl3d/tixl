# DrawPointSprites

*in [Lib.render.sprite](README.md)*

Draws a sprite quad for each point, using the size, pivot and texture coordinates from a sprite buffer.

Each quad is placed at the point position and oriented by the point rotation. The texture is interpreted as a multichannel signed distance field (MSDF), so the points and sprites from [TextSprites] can be drawn as crisp text at any size. Sprites are assigned to points by index, repeating if there are fewer sprites than points.

AKA: glyph, text, quads, particles

See also: [TextSprites], [DrawPointSpritesShaded], [DrawBillboards]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Points** (BufferWithViews Required) | Points defining position, color and scale of each sprite. |
| **SpriteBuffer** (BufferWithViews Required) | Sprite definitions, e.g. from [TextSprites]. |
| **Texture_** (Texture2D Required) | MSDF texture, e.g. the font texture from [TextSprites]. |
| **Color** (Vector4) | — |
| **Size** (Single) | Scale factor for all sprites. |
| **ScaleFactor** (Int32) | Selects a point attribute (F1 or F2) that is multiplied with the sprite size. |
| **UsePointScale** (Boolean) | Multiplies the sprite size with the scale of each point. |
| **AlphaCutOff** (Single) | Pixels with a shape coverage below this threshold are discarded. Useful in combination with EnableDepthWrite. |
| **EnableDepthWrite** (Boolean) | — |
| **BlendMode** (Int32) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

