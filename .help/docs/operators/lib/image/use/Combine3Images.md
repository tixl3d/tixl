# Combine3Images

*in [Lib.image.use](README.md)*

Combines channels of up to three images into the RGB channels of a new image.

For each output channel the source image and channel can be selected.

AKA: merge, channels, pack, swizzle

See also: [BlendImages], [Blend], [BlendWithMask], [ChannelMixer]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **ImageA** (Texture2D Required) | — |
| **ColorA** (Vector4) | — |
| **ImageB** (Texture2D Required) | — |
| **ColorB** (Vector4) | — |
| **ImageC** (Texture2D Required) | — |
| **ColorC** (Vector4) | — |
| **SelectChannel_R** (Int32) | — |
| **SelectChannel_G** (Int32) | — |
| **SelectChannel_B** (Int32) | — |
| **SelectAlphaChannel** (Int32) | — |
| **GenerateMips** (Boolean) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

