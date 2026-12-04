# SampleGradient

*in [Lib.numbers.color](README.md)*

Defines a gradient and samples a color from it.

The first output returns the color at SamplePos, the second output the gradient itself, which can be used by [GradientsToTexture] or other operators.

Tips:
- Left-click on the gradient in the graph or parameter window to add a color step.
- Drag a color step to the lower border to remove it.
- Right-click the gradient in the parameter window to change the interpolation mode or save presets.

See also: [BuildGradient], [DefineGradient]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **SamplePos** (Single Relevant) | Normalized position (0…1) on the gradient. |
| **Gradient** (Gradient) | — |
| **OverrideInterpolation** (Boolean) | — |
| **Interpolation** (Int32) | Interpolation between the color steps. Only used if OverrideInterpolation is enabled. |

## Outputs
| Name | Type |
|---|---|
| **Color** | System.Numerics.Vector4 |
| **OutGradient** | T3.Core.DataTypes.Gradient |

