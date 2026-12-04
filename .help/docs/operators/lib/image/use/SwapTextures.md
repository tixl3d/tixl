# SwapTextures

*in [Lib.image.use](README.md)*

Swaps two textures if EnableSwap is true.

This can be used to implement double buffering (ping-pong) for feedback or compute shader effects.

AKA: pingpong, doublebuffer, swap

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **TextureAInput** (Texture2D Required) | — |
| **TextureBInput** (Texture2D Required) | — |
| **EnableSwap** (Boolean) | — |

## Outputs
| Name | Type |
|---|---|
| **TextureA** | T3.Core.DataTypes.Texture2D |
| **TextureB** | T3.Core.DataTypes.Texture2D |

