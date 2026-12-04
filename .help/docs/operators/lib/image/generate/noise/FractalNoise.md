# FractalNoise

*in [Lib.image.generate.noise](README.md)*

Generates fractal noise (also known as pink or fractional noise) by layering several octaves of noise.

It can be used to create patterns that look like clouds, smoke, dust or scratches on film.

AKA: perlin, simplex, fbm, clouds, turbulence

See also: [TileableNoise], [WorleyNoise], [ShardNoise], [Grain]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **ColorA** (Vector4) | — |
| **ColorB** (Vector4) | — |
| **GainAndBias** (Vector2) | Applies gain (X) and bias (Y) to the noise value before mixing ColorA and ColorB. |
| **Scale** (Single) | — |
| **Stretch** (Vector2) | — |
| **Offset** (Vector2) | — |
| **RandomPhase** (Single) | — |
| **Iterations** (Int32) | Number of noise octaves that are layered (1 to 5). More octaves add finer detail. |
| **WarpXY** (Vector2) | — |
| **WarpZ** (Single) | — |
| **Resolution** (Int2) | — |
| **GenerateMips** (Boolean) | — |
| **OutputFormat** (Format) | — |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

