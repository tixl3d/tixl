# SampleGltfAnimation

*in [Lib.render.skinning](README.md)*

Samples an animation clip of a loaded glTF scene into a pose with one point per joint.

Connect the setup of a [LoadGltfScene] with an animated model and feed the pose into [PoseToSkinMatrices]. Without a connection to OverrideTime, the clip follows the playback time. A connected OverrideTime is interpreted in seconds.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Setup** (SceneSetup) | Setup of a [LoadGltfScene] with an animated model. |
| **ClipIndex** (Int32) | Index of the animation clip. Wraps around the number of clips. |
| **SkeletonIndex** (Int32) | Index of the skeleton in the setup. Wraps around the number of skeletons. |
| **OverrideTime** (Single) | If connected, the clip is sampled at this time in seconds instead of the playback time. |
| **Loop** (Boolean) | If enabled, the clip repeats. Otherwise the time is clamped to the clip duration. |

## Outputs
| Name | Type |
|---|---|
| **Pose** | T3.Core.DataTypes.Point[] |

