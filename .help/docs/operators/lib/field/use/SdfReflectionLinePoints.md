# SdfReflectionLinePoints

*in [Lib.field.use](README.md)*

Shoots rays from points along their negative Z axis and reflects them on the surface of an SDF, outputting the ray paths as lines.

Each input point produces a line of points followed by a separator, which can be drawn with [DrawLines].

See also: [RaymarchPoints], [RaymarchField]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Points** (BufferWithViews Required) | — |
| **Field** (ShaderGraphNode Required) | — |
| **MaxReflectionCount** (Int32) | Number of reflections, clamped to 0..10. |
| **MaxSteps** (Int32) | Maximum number of raymarching steps per ray, clamped to 1..100. |
| **MinDistance** (Single) | Distance at which a ray counts as hitting the surface. |
| **StepDistanceFactor** (Single) | Multiplies each step. Values below 1 reduce overshooting for fields with artifacts. |
| **WriteDistanceTo** (Int32) | Writes the travelled distance into F1 or F2. |
| **WriteStepCountTo** (Int32) | Writes the step or reflection index into F1 or F2. |
| **NormalSamplingDistance** (Single) | Offset used to compute the surface normal for reflections. |
| **MaxDistance** (Single) | Distance after which a ray stops. |

## Outputs
| Name | Type |
|---|---|
| **Result2** | T3.Core.DataTypes.BufferWithViews |

