# BlendPoses

*in [Lib.render.skinning](README.md)*

Blends two poses joint by joint - positions and scales linearly, orientations with slerp.

An optional WeightMask pose scales the blend factor per joint with its F1 value, e.g. to blend only the upper body toward the second pose.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **PoseA** (Point[] Required) | — |
| **PoseB** (Point[] Required) | — |
| **Blend** (Single) | 0 returns PoseA, 1 returns PoseB. |
| **WeightMask** (Point[]) | Optional pose whose F1 values scale the blend factor per joint. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Point[] |

