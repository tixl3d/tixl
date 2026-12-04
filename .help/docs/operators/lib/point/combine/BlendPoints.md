# BlendPoints

*in [Lib.point.combine](README.md)*

Blends between two point buffers with different transition modes.

See also: [BlendMeshToPoints], [SnapToPoints]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **PointsA_** (BufferWithViews Required) | — |
| **PointsB_** (BufferWithViews Required) | — |
| **BlendFactor** (Single) | 0 shows PointsA, 1 shows PointsB.<br/><br/>With BlendMode Mix, values outside 0...1 overshoot. With MixWithSlidingRangeSmooth, the transition loops. |
| **Scatter** (Single) | Adds random offsets to the positions during the transition. |
| **BlendMode** (Int32) | Mix: uses BlendFactor.<br/>UseA_F1: uses the F1 attribute of PointsA as blend factor.<br/>UseB_F1: uses 1 - F1 of PointsB.<br/>MixWithSlidingRange(Smooth): sweeps the transition along the point index. |
| **RangeWidth** (Single) | Width of the transition range for the MixWithSlidingRange modes. |
| **Pairing** (Int32) | — |

## Outputs
| Name | Type |
|---|---|
| **OutBuffer** | T3.Core.DataTypes.BufferWithViews |

