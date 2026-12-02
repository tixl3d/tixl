# MakeTileableImageAdvanced

*in [Lib.image.transform](README.md)*

Makes an image tileable by blending its edges with the opposite side using a linear falloff combined with an adjustable noise pattern.

The noise breaks up the straight transition that can be visible with the simpler [MakeTileableImage].

AKA: seamless, tile, wrap

See also: [MakeTileableImage], [TileableNoise]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **ImageA** (Texture2D) | — |
| **EdgeFallOff** (Single) | Size of the blended transition at the edges. |
| **TilingMode** (Int32) | 0: no tiling<br/>1: horizontal tiling only<br/>2: vertical tiling only<br/>3: horizontal and vertical tiling |
| **AddNoiseToTransition** (Boolean) | Adds a noise pattern to the transition. |
| **FadeOut** (Single) | Intensity of the noise pattern in the transition. |
| **Scale** (Single) | Size of the noise pattern. |
| **Phase** (Single) | Changes the noise pattern. Can be animated, for example with [Time]. |

## Outputs
| Name | Type |
|---|---|
| **Selected** | T3.Core.DataTypes.Texture2D |

