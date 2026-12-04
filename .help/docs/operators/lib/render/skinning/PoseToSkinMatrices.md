# PoseToSkinMatrices

*in [Lib.render.skinning](README.md)*

Converts a skeleton pose into a buffer of skinning matrices for [SkinMesh].

The skeleton is taken from the Setup of a [LoadGltfScene] with a rigged model. The optional Pose input expects one point per joint with joint-local position, orientation and scale. Without a pose, the rest pose is used, which reproduces the bind pose.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Setup** (SceneSetup Required) | Scene setup with the skeleton, e.g. from [LoadGltfScene] or [SkeletonFromPoints]. |
| **Pose** (Point[] Required) | Optional pose with one point per joint. If not connected, the rest pose is used. |
| **SkeletonIndex** (Int32) | Index of the skeleton in the setup. Wraps around the number of skeletons. |

## Outputs
| Name | Type |
|---|---|
| **SkinMatrices** | T3.Core.DataTypes.BufferWithViews |

