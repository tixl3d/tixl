# TransformField

*in [Lib.field.space](README.md)*

Moves, rotates, scales and shears the incoming field.

Non-uniform Scale and Shear distort distances and can cause raymarching artifacts. It needs an incoming field like [BoxSDF] or [TorusSDF]. Render the result with [RaymarchField] and inspect it with [VisualizeFieldDistance].

See also: [Translate], [RotateField]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputField** (ShaderGraphNode Required) | — |
| **Translation** (Vector3) | — |
| **Rotation** (Vector3) | Rotation in degrees around X, Y and Z. |
| **Scale** (Vector3) | — |
| **UniformScale** (Single) | Uniform scale. Unlike Scale, this keeps distances correct. |
| **Shear** (Vector3) | — |
| **Pivot** (Vector3) | Center for rotation and scaling. |
| **RotateFieldVecs** (Boolean) | Also rotates the vectors stored in the XYZ channels of the field, e.g. for vector fields used with [ApplyVectorField]. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

