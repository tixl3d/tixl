# TileableNoise

*in [Lib.image.generate.noise](README.md)*

Generates fractal Perlin noise that repeats seamlessly at the image borders.

Useful for textures that are repeated on surfaces or scrolled endlessly.

AKA: perlin, seamless, tileable, clouds, fbm

See also: [FractalNoise], [MakeTileableImage], [WorleyNoise]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **ColorA** (Vector4) | — |
| **ColorB** (Vector4) | — |
| **Detail** (Int32) | The base period of the repeated noise. |
| **Octaves** (Int32) | Number of noise layers that are combined. |
| **Gain** (Single) | Amplitude factor applied for each successive octave. |
| **Lacunarity** (Single) | Frequency factor applied for each successive octave. |
| **RandomPhase** (Single) | The third coordinate of the 3D noise. Can be used for animations. |
| **Offset** (Vector2) | — |
| **Contrast** (Single) | — |
| **GainAndBias** (Vector2) | — |
| **Scale** (Single) | An additional scale factor. Values other than 1 break the seamless tiling. |
| **Resolution** (Int2) | — |
| **GenerateMips** (Boolean) | — |
| **OutputFormat** (Format) | — |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

