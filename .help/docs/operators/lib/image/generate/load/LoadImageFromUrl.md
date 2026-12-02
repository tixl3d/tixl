# LoadImageFromUrl

*in [Lib.image.generate.load](README.md)*

Loads an image from a URL as a texture.

The image is not cached and is reloaded when the URL changes or an update is triggered.

AKA: download, web, http

See also: [LoadImage], [RequestUrl], [UseFallbackTexture]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Url** (String) | — |
| **TriggerUpdate** (Boolean) | — |

## Outputs
| Name | Type |
|---|---|
| **Texture** | T3.Core.DataTypes.Texture2D |
| **ShaderResourceView** | T3.Graphics.Compat.ShaderResourceView |

