# LoadImage

*in [Lib.image.generate.load](README.md)*

Loads an image file as a texture.

Most common image formats are supported, but only with 8-bit precision. Mipmaps are created automatically. Image effect operators use the resolution of the loaded image for their results.

AKA: image, file, texture, picture, import

See also: [LoadImageFromUrl], [LoadSvgAsTexture2D], [ImageSequenceClip]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Path** (String) | — |
| **CacheResources** (Boolean) | Caches textures for fast switching. Project images reload on save. Disable to clear the cache. |

## Outputs
| Name | Type |
|---|---|
| **Texture** | T3.Core.DataTypes.Texture2D |

