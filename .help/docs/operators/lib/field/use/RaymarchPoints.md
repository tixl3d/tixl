# RaymarchPoints

*in [Lib.field.use](README.md)*

Moves points along their negative Z axis until they hit the surface of an SDF, optionally reflecting them.

Each input point produces a line of points (start, hits and reflections) followed by a separator, which can be drawn with [DrawLines]. This can be used to visualize raymarching or to simulate rays reflected from an SDF surface.

See also: [SdfReflectionLinePoints], [RaymarchField]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Field** (ShaderGraphNode Required) | — |
| **Points** (BufferWithViews Required) | — |
| **MaxSteps** (Int32) | Maximum number of raymarching steps per ray, clamped to 1..100. |
| **MinDistance** (Single) | Distance at which a ray counts as hitting the surface. |
| **StepDistanceFactor** (Single) | Multiplies each step. Values below 1 reduce overshooting for fields with artifacts. |
| **MaxReflectionCount** (Int32) | Number of reflections, clamped to 0..10. |
| **Mode** (Int32) | Raymarch: outputs only the start point and the hit points. KeepSteps: outputs every raymarching step. |
| **WriteDistanceTo** (Int32) | Writes the travelled distance into F1 or F2. |
| **WriteStepCountTo** (Int32) | Writes the step or reflection index into F1 or F2. |
| **NormalSamplingDistance** (Single) | Offset used to compute the surface normal for reflections. |
| **MaxDistance** (Single) | Distance after which a ray stops. |

## Outputs
| Name | Type |
|---|---|
| **Result2** | T3.Core.DataTypes.BufferWithViews |

