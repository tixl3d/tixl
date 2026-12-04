# SkinPoints

*in [Lib.render.skinning](README.md)*

Deforms a point buffer with skin weights and skinning matrices - the point counterpart of [SkinMesh], so particles and point effects can ride a rig.

Generate the weights with [BindToSkeleton] (with the same point buffer connected to its Points input). Separator points and points outside every envelope pass through unchanged.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Points** (BufferWithViews Required) | Points in their bind pose. |
| **SkinWeights** (BufferWithViews Required) | Skin weights for the points from [BindToSkeleton]. |
| **SkinMatrices** (BufferWithViews Required) | Skinning matrices from [PoseToSkinMatrices]. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.BufferWithViews |

