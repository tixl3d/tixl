# PoseFromPoints

*in [Lib.render.skinning](README.md)*

Converts object-space points (e.g. an animated spline read back with [ReadPointsFromGpu]) into a joint-local pose for the given skeleton.

This is the animation source for rigs built with [SkeletonFromPoints]: the points must come from the same source and in the same order the skeleton was built from. Missing joints keep their rest transform.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Points** (StructuredList Required) | CPU point list in object space, in the same order the skeleton was built from. |
| **Setup** (SceneSetup Required) | Skeleton setup from [SkeletonFromPoints]. |
| **SkeletonIndex** (Int32) | Index of the skeleton in the setup. Wraps around the number of skeletons. |

## Outputs
| Name | Type |
|---|---|
| **Pose** | T3.Core.DataTypes.Point[] |

