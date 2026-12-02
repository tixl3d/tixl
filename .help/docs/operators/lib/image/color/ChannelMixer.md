# ChannelMixer

*in [Lib.image.color](README.md)*

Computes each output channel as a weighted sum of the input RGBA channels plus an offset.

Each Multiply parameter defines how much of the input R, G, B and A contributes to one output channel. Finally Add is added to each output component. This allows converting to grayscale, extracting the alpha channel, inverting an image or swapping color channels. Check the presets for examples.

AKA: swizzle, matrix, channels

See also: [AdjustColors], [Combine3Images]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Texture2d** (Texture2D Required) | — |
| **MultiplyR** (Vector4) | Weights of the input R, G, B and A channels for the output red channel. |
| **MultiplyG** (Vector4) | Weights of the input R, G, B and A channels for the output green channel. |
| **MultiplyB** (Vector4) | Weights of the input R, G, B and A channels for the output blue channel. |
| **MultiplyA** (Vector4) | Weights of the input R, G, B and A channels for the output alpha channel. |
| **Add** (Vector4) | Offset added to the output R, G, B and A channels. |
| **GenerateMipmaps** (Boolean) | — |
| **ClampResult** (Boolean) | Clamps negative colors and alpha to the range 0 to 1. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

