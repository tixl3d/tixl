# OverrideJoint

*in [Lib.render.skinning](README.md)*

Adjusts a single joint of a pose with offsets from graph inputs - e.g. to aim a head or twist a bone procedurally on top of a sampled animation.

The rotation offset is in degrees and applied in the joint's local frame.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Pose** (Point[]) | Pose with one point per joint, e.g. from [SampleGltfAnimation]. |
| **JointIndex** (Int32) | Index of the joint to adjust. Invalid indices leave the pose unchanged. |
| **RotationOffset** (Vector3) | Rotation in degrees applied in the joint's local frame. |
| **TranslationOffset** (Vector3) | Added to the local position of the joint. |
| **ScaleFactor** (Vector3) | Multiplied with the local scale of the joint. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.Point[] |

