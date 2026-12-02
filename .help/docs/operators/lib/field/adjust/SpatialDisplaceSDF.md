# SpatialDisplaceSDF

*in [Lib.field.adjust](README.md)*

Warps the space of the incoming SDF with 3D simplex noise.

The position is offset by three independent noise samples, one per axis, before the field is evaluated. Unlike [NoiseDisplaceSDF], this distorts the shape itself instead of only changing the distance. Strong values break the Lipschitz continuity and may need a lower StepSize in [RaymarchField].

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputField** (ShaderGraphNode Required) | — |
| **Amount** (Single) | Maximum offset of the sample position in world units. |
| **Scale** (Single) | Size of the noise features. |
| **vScale** (Vector3) | Per-axis multiplier for Scale. |
| **Offset** (Vector3) | Offset of the noise field. Animate it to make the distortion flow. |
| **SamplePos** (Vector3) | Per-axis offset between the three noise samples. Set to 0 to use the same noise for all axes. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.ShaderGraphNode |

