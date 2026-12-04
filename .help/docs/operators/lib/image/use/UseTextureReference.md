# UseTextureReference

*in [Lib.image.use](README.md)*

Provides a reference to the texture of a [RenderTarget] to implement feedback effects.

Connect the Reference output to the TextureReference input of a [RenderTarget]. The Texture and DepthTexture outputs then provide that render target's textures, which can be used inside the content it renders.

AKA: feedback, reference

## Outputs
| Name | Type |
|---|---|
| **Reference** | T3.Core.DataTypes.RenderTargetReference |
| **Texture** | T3.Core.DataTypes.Texture2D |
| **DepthTexture** | T3.Core.DataTypes.Texture2D |
| **NormalTexture** | T3.Core.DataTypes.Texture2D |

