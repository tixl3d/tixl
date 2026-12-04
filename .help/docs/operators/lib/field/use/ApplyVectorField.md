# ApplyVectorField

*in [Lib.field.use](README.md)*

Orients points along the vectors of a field, and can write the vector length or distance into F1 or F2.

This expects a vector field with signed XYZ directions in world space, e.g. from [SdfToVector] or [ToroidalVortexField], not a color field.

See also: [SdfToVector], [SampleFieldPoints]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Points** (BufferWithViews Required) | — |
| **Strength** (Single) | Blends between the original and the new orientation and F values. |
| **StrengthFactor** (Int32) | Multiplies Strength with F1 or F2 of each point. |
| **Normalize** (Boolean) | Uses a length of 1 for all vectors. |
| **VectorField** (ShaderGraphNode Required) | — |
| **UpVector** (Vector3) | Up direction used to build the orientation. |
| **ClampLength** (Single) | Maximum vector length. Negative values disable clamping. |
| **ScaleLength** (Single) | Multiplies the vector length and the distance written to F1 or F2. |
| **SetFx1To** (Int32) | Keep: leaves F1 unchanged. Magnitude: writes the vector length. Distance: writes the distance (W channel) of the field. |
| **SetFx2To** (Int32) | Like SetFx1To, for F2. |

## Outputs
| Name | Type |
|---|---|
| **Result2** | T3.Core.DataTypes.BufferWithViews |

