# RadialRepeat

*in [Lib.image.fx.distort](README.md)*

Mirrors the input image with radial symmetry around a center into the given number of slices.

AKA: kaleidoscope, mirror, symmetry

See also: [MirrorRepeat], [KochKaleidoskope]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D) | — |
| **Offset** (Vector2) | Shifts the image that is sampled into each slice. |
| **Slices** (Single) | The number of radial mirror slices. |
| **RotateSlice** (Single) | Rotates the image within each slice. |
| **Zoom** (Single) | — |
| **WrapMode** (Int32) | — |
| **Rotate** (Single) | Rotates the final image. |
| **CenterPosition** (Vector2) | Center of the symmetry. |
| **Resolution** (Int2) | Overrides the output resolution. 0 uses the resolution of the input image. |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

