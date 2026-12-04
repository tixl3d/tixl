# SoftTransformPoints

*in [Lib.point.transform](README.md)*

Transforms points inside a volume with a soft falloff. Experimenting with different FallOff parameters can provide a wide variety of effects.

The rotation is not provided as combined Euler angles to allow multiple revolutions. This operator is almost identical to combining [SelectPoints] and [TransformPoints].

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Points** (BufferWithViews Required) | — |
| **Amount** (Single) | — |
| **Translate** (Vector3) | — |
| **Dither** (Single) | — |
| **Stretch** (Vector3) | — |
| **Scale** (Single) | — |
| **Rotate** (Vector3) | — |
| **ScaleW** (Single) | — |
| **OffsetW** (Single) | — |
| **VolumeCenter** (Vector3) | — |
| **VolumeType** (Int32) | — |
| **VolumeStretch** (Vector3) | — |
| **VolumeSize** (Single) | — |
| **FallOff** (Single) | — |
| **Bias** (Single) | — |
| **UseWAsWeight** (Boolean) | — |
| **Visibility** (GizmoVisibility) | — |
| **GainAndBias** (Vector2) | — |
| **StrengthFactor** (Int32) | — |
| **Space** (Int32) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.BufferWithViews |

