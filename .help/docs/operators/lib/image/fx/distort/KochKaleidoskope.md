# KochKaleidoskope

*in [Lib.image.fx.distort](README.md)*

Creates a kaleidoscope effect based on the Koch snowflake fractal curve.

Angle only has an effect when Steps is set to 2 or higher.

AKA: kaleidoscope, fractal, snowflake, mirror

See also: [MirrorRepeat], [RadialRepeat], [TransformImage], [MosiacTiling], [VoronoiCells], [SubdivisionStretch]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D) | — |
| **Offset** (Vector2) | — |
| **Angle** (Single) | — |
| **Steps** (Int32) | Number of fractal folding iterations. |
| **Rotate** (Single) | Rotates the source image in degrees. |
| **Scale** (Single) | — |
| **Center** (Vector2) | — |
| **ShadeSteps** (Single) | — |
| **ShadeFolds** (Single) | — |
| **Resolution** (Int2) | — |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

