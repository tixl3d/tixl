# SkeletonFromPoints

*in [Lib.render.skinning](README.md)*

Builds a skeleton from a CPU point list, e.g. a spline chain read back with [ReadPointsFromGpu].

The points define the rest pose in object space. By default each point parents to the previous one (separator points with NaN scale split chains); with UseF2AsParent the F2 attribute is read as parent point index. The resulting setup feeds [PoseToSkinMatrices], [BindToSkeleton] and [PoseFromPoints].

Tips:
- Feed a static snapshot ([ReadPointsFromGpu] without UpdateContinuously) so the rest pose does not change every frame.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Points** (StructuredList Required) | CPU point list defining the joints in their rest pose. |
| **UseF2AsParent** (Boolean) | If enabled, the F2 attribute of each point is used as the index of its parent point. Otherwise each point parents to the previous one. |

## Outputs
| Name | Type |
|---|---|
| **Setup** | T3.Core.DataTypes.SceneSetup |

