# ImageFFT

*in [Lib.image.transform](README.md)*

Computes the discrete Fourier transform of an image or its inverse.

The RG and BA channels of the texture each store one complex value (real, imaginary). The texture size is expected to be a power of two.

AKA: fourier, fft, frequency, spectrum

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Image** (Texture2D) | — |
| **Inverse** (Boolean) | Computes the inverse transform from frequency space back to image space. |
| **Direction** (Int32) | Transforms rows (Horizontal), columns (Vertical) or both. |
| **Normalization** (Int32) | Ortho: scales both transforms by 1/sqrt(N).<br/>Backward: scales only the inverse transform by 1/N.<br/>Forward: scales only the forward transform by 1/N. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Texture2D |

