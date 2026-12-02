# Fxaa

*in [Lib.image.use](README.md)*

Smooths jagged edges of an image with Fast Approximate Anti-Aliasing (FXAA).

Useful as a post effect for SDF or raymarching renderings that cannot use multisampling.

AKA: antialiasing, aa, smooth, jaggies

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D Required) | — |
| **Preset** (Int32) | — |
| **KeepAlpha** (Boolean) | Keeps the original alpha channel instead of setting it to 1. |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

