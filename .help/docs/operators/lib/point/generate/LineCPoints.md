# LineCPoints

*in [Lib.point.generate](README.md)*

CPU twin of [LinePoints]: generates points along a line with the same parameters and math as the GPU op.

Use it where the point list is needed on the CPU - geometry ops, fields, or fracture seeds for [VoronoiFracture].

AKA: line, linear points, cpu points

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Count** (Int32) | — |
| **Center** (Vector3) | — |
| **Direction** (Vector3) | — |
| **Length** (Single) | — |
| **Pivot** (Single) | — |
| **GainAndBias** (Vector2) | — |
| **Scale** (Vector2) | — |
| **F1** (Vector2) | — |
| **F2** (Vector2) | — |
| **ColorA** (Vector4) | — |
| **ColorB** (Vector4) | — |
| **Orientation** (Int32) | — |
| **Twist** (Single) | — |
| **OrientationAxis** (Vector3) | — |
| **OrientationAngle** (Single) | — |
| **AddSeparator** (Boolean) | — |

## Outputs
| Name | Type |
|---|---|
| **PointList** | T3.Core.DataTypes.StructuredList |
| **Result** | T3.Core.DataTypes.Point[] |

