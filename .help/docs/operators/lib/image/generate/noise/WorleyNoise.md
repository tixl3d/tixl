# WorleyNoise

*in [Lib.image.generate.noise](README.md)*

Generates cellular noise based on the distances to randomly placed feature points.

The methods use different distance metrics (Euclidean, Manhattan, Chebyshev) and either the distance to the nearest point (F1) or the difference between the second-nearest and nearest point (F2-F1), which creates cell borders. It can be used for organic textures as well as technical surfaces. Combine it with [Steps] or [DetectEdges].

AKA: voronoi, cellular, cells

See also: [FractalNoise], [ShardNoise], [VoronoiCells]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Texture** (Texture2D) | — |
| **TextureBlend** (Single) | — |
| **ColorA** (Vector4) | — |
| **ColorB** (Vector4) | — |
| **Scale** (Single) | — |
| **Stretch** (Vector2) | — |
| **Offset** (Vector2) | — |
| **Phase** (Single) | — |
| **Randomness** (Single) | Scales the random offsets of the feature points. 0 places them on a regular grid. |
| **Clamping** (Vector2) | — |
| **GainAndBias** (Vector2) | — |
| **Method** (Int32) | — |
| **Resolution** (Int2) | — |
| **GenerateMips** (Boolean) | — |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

