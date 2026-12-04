# SplinePoints

*in [Lib.point.combine](README.md)*

Samples a smooth Bezier spline through the connected point lists and returns evenly distributed points.

At least two point lists must be connected; they are joined in order. Outputs both a GPU buffer and a CPU list.

See also: [ResampleLinePoints], [PairPointsForSplines]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **SampleCount** (Int32) | Number of resulting points (1...1000). |
| **PreSampleSteps** (Int32) | Sampling steps per segment used to measure the spline length for even distribution (5...100). |
| **UpVector** (Vector3) | — |
| **Curvature** (Single) | — |
| **Points** (StructuredList) | — |

## Outputs
| Name | Type |
|---|---|
| **OutBuffer** | T3.Core.DataTypes.BufferWithViews |
| **SampledPoints** | T3.Core.DataTypes.StructuredList |

