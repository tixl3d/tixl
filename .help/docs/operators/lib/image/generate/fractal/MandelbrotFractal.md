# MandelbrotFractal

*in [Lib.image.generate.fractal](README.md)*

Renders the Mandelbrot set colored by a gradient of the smooth iteration count.

AKA: fractal, mandelbrot

See also: [FractalNoise]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Phase** (Single) | Shifts the gradient lookup. |
| **Scale** (Single) | Zoom as power of ten: each step of 1 zooms in by a factor of 10. |
| **Offset** (Vector2) | Position in the complex plane at the image center. |
| **ColorScale** (Single) | Number of iterations covered by one repetition of the gradient. |
| **Gradient** (Gradient) | — |

## Outputs
| Name | Type |
|---|---|
| **TextureOutput** | T3.Core.DataTypes.Texture2D |

