# ResampleLinePoints

*in [Lib.point.modify](README.md)*

Creates a new buffer with a given number of points evenly interpolated along the connected line points, optionally smoothing them.

Useful to increase or reduce the resolution of a line or to round off hard corners. Position, color, scale, F1 and F2 are interpolated.

AKA: resample, smooth, interpolate

See also: [SubdivideLinePoints], [SplinePoints]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Points** (BufferWithViews Required) | — |
| **Count** (Int32) | The number of resulting points. |
| **RangeMode** (Int32) | StartLength: SampleRange X is the start and Y the length of the sampled range.<br/>StartEnd: SampleRange X and Y are start and end.<br/><br/>Both are normalized to the line (0...1). Points outside 0...1 become separators. |
| **SampleRange** (Vector2) | Part of the source line to resample, normalized 0...1. See RangeMode. |
| **SmoothDistance** (Single) | The smoothing distances for sampling. E.g. 1 rounding over the neighbour points. 2 rounding across two neighbours, etc. |
| **Samples** (Int32) | The sample count used for smoothing out the result. <br/>Because higher values can have a significant performance impact, the max count is 10. |
| **Rotation** (Int32) | Defines how rotation of the interpolated points is computed. <br/>This rotation can be relevant when resulting points are used for instantiating or repeating other points.<br/><br/>In some situations, the rotation is already inconsistent, e.g. when the position of the points has been randomized without adjusting the rotation. In this case, recomputing the rotation from the line's tangent can be helpful. |
| **RotationUpVector** (Vector3) | When using the "Recompute" rotation mode, this will be used as the up-vector to compute the normal direction of the line.<br/>This basically defines how the line twists around its forward direction.<br/><br/>If the direction of the approaches the up vector, the result becomes unstable because of gimbal lock. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.BufferWithViews |

