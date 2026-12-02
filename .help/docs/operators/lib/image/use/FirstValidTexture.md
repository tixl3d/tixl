# FirstValidTexture

*in [Lib.image.use](README.md)*

Outputs the first connected texture that is not null.

Useful to provide a fallback when an upstream operator (e.g. a file or video loader) fails to produce a texture.

See also: [UseFallbackTexture], [PickTexture]

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

