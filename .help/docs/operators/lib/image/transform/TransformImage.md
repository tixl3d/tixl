# TransformImage

*in [Lib.image.transform](README.md)*

Moves, rotates and scales an image, with wrap modes like repeat, mirror, clamp and border for the area outside.

This makes it useful for tiling textures, patterns and decals.

AKA: transform, move, rotate, scale, tile, offset

See also: [MirrorRepeat], [KochKaleidoskope], [Crop]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D Required) | — |
| **Offset** (Vector2) | — |
| **Stretch** (Vector2) | Scales the image horizontally (X) and vertically (Y). |
| **Scale** (Single) | — |
| **Rotation** (Single) | Rotation in degrees. |
| **Resolution** (Int2) | Overrides the output resolution. If 0, the resolution of the input image is used. |
| **ResolutionFactor** (Vector2) | Multiplies the output resolution. Values below 1 can be used to downscale the image. |
| **GenerateMips** (Boolean) | — |
| **Filter** (Filter) | Texture filtering used for sampling the image. |
| **WrapMode** (Int32) | How the area outside the image is rendered. |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

