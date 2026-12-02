# SampleCPoints

*in [Lib.point.helper](README.md)*

Samples a position and orientation on a CPU point list using cubic Bézier interpolation.

The tangents follow the Z axis of the point orientations, so the path leaves and enters each point along its forward direction. The result is a single point that can animate cameras and other objects, e.g. with [CPointToCamera].

AKA: SampleCpuPoints, cpu points

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **PointList** (StructuredList) | — |
| **SamplePos** (Single) | Index-based position: 0 is the first point, 1 the second, and so on. Fractions interpolate between neighbors. |
| **TangentScale** (Single) | Length of the tangents relative to the segment length. 0 creates straight segments. |

## Outputs
| Name | Type |
|---|---|
| **ResultPoint** | T3.Core.DataTypes.StructuredList |

