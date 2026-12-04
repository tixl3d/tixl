# PickColorFromImage

*in [Lib.numbers.color](README.md)*

Returns the color of a texture at the given position.

The texture is copied back from the GPU to the CPU, which can be slow for large images.

See also: [SampleGradient]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputImage** (Texture2D Required) | — |
| **Position** (Vector2) | Normalized position in the image.<br/>X: 0 left … 1 right<br/>Y: 0 top … 1 bottom |
| **AlwaysUpdate** (Boolean) | If enabled, the image is read back every frame. Needed for images that change over time (video, animation). |

## Outputs
| Name | Type |
|---|---|
| **Output** | System.Numerics.Vector4 |

