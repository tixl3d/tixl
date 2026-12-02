# UseFallbackTexture

*in [Lib.image.use](README.md)*

Outputs a fallback texture if the main texture is missing.

For example, this can provide a replacement if an image from [LoadImageFromUrl] cannot be loaded because of a missing internet connection.

AKA: fallback, default, placeholder

See also: [FirstValidTexture], [UnsplashAPI]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **TextureA** (Texture2D Required) | Main texture. |
| **Fallback** (Texture2D Required) | Texture used if TextureA is null. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

