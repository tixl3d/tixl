# AdditivePose

*in [Lib.render.skinning](README.md)*

Layers an additive pose on top of a base pose.

The additive contribution is the difference between the Additive pose and the skeleton's rest pose, scaled by Weight. Joints where the additive pose equals the rest pose stay untouched, so additive clips can target only a few joints.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **BasePose** (Point[]) | Pose with one point per joint, e.g. from [SampleGltfAnimation]. |
| **Additive** (Point[]) | Pose whose difference to the rest pose is added to BasePose. |
| **Setup** (SceneSetup) | Scene setup with the skeleton, e.g. from [LoadGltfScene] or [SkeletonFromPoints]. |
| **SkeletonIndex** (Int32) | Index of the skeleton in the setup. Wraps around the number of skeletons. |
| **Weight** (Single) | 0 keeps the base pose, 1 adds the full difference. Values above 1 exaggerate it. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Point[] |

