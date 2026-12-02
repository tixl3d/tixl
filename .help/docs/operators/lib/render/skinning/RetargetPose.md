# RetargetPose

*in [Lib.render.skinning](README.md)*

Transfers a pose from one skeleton to another by matching joint names (case-insensitive).

Rotations are transferred as deltas relative to each skeleton's rest pose, so rigs with different bone orientations and proportions stay intact. Joints without a name match keep their rest transform. TranslationScale controls how much of the source's joint translations (e.g. root motion) is applied - 0 keeps the target's rest translations.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Pose** (Point[]) | Pose of the source skeleton. |
| **SourceSetup** (SceneSetup) | Setup containing the skeleton the pose was made for. |
| **SourceSkeletonIndex** (Int32) | Index of the skeleton in the setup. Wraps around the number of skeletons. |
| **TargetSetup** (SceneSetup) | Setup containing the skeleton the pose is transferred to. |
| **TargetSkeletonIndex** (Int32) | Index of the skeleton in the setup. Wraps around the number of skeletons. |
| **TranslationScale** (Single) | Amount of the source joint translations (e.g. root motion) relative to the rest pose that is applied. 0 keeps the target's rest translations. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Point[] |

