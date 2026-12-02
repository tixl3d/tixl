# DrawPointSpritesShaded

*in [Lib.render.sprite](README.md)*

Draws a sprite quad for each point like [DrawPointSprites], but shaded with the PBR material, environment and point lights of the context.

The quads are oriented by the point rotation and use it to compute their surface normal. The texture is interpreted as a multichannel signed distance field (MSDF), e.g. from [TextSprites].

AKA: glyph, text, quads, lit

See also: [DrawPointSprites], [TextSprites], [SetMaterial]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **GPoints** (BufferWithViews Required) | Points defining position, rotation, color and scale of each sprite. |
| **Sprites** (BufferWithViews Required) | Sprite definitions, e.g. from [TextSprites]. |
| **Texture** (Texture2D Required) | MSDF texture, e.g. the font texture from [TextSprites]. |
| **Color** (Vector4) | — |
| **Size** (Single) | Scale factor for all sprites. |
| **AlphaCutOff** (Single) | Pixels with a shape coverage below this threshold are discarded. |
| **EnableDepthWrite** (Boolean) | — |
| **BlendMod** (Int32) | — |
| **Culling** (CullMode) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

