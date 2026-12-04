# DefineIqGradient

*in [Lib.numbers.floats.process](README.md)*

Defines a gradient with the procedural cosine palette by Inigo Quilez.

Each color channel is computed as A + B * cos(2π * (C * t + D)). It takes some experimentation to get under control, but can be very useful to find ABCD combinations for shaders.

See also: [SampleGradient]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **A_Brightness** (Vector4) | A: base value per channel (RGBA). |
| **B_Contrast** (Vector4) | B: amplitude of the cosine per channel. |
| **C_Frequency** (Vector4) | C: number of cosine cycles across the gradient per channel. |
| **D_Phase** (Vector4) | D: phase offset per channel. |
| **Phase** (Single) | Shifts the whole gradient. |
| **NumOfSteps** (Int32) | Number of gradient steps, 1 to 256. |
| **Interpolation** (Int32) | — |

## Outputs
| Name | Type |
|---|---|
| **Gradient** | T3.Core.DataTypes.Gradient |

