# BindToSkeleton

*in [Lib.render.skinning](README.md)*

Generates skin weights for geometry that has none, using distance-to-bone envelopes on the skeleton's rest pose.

Connect either a Mesh or a point buffer - the weights output then feeds [SkinMesh] or [SkinPoints] together with the matrices from [PoseToSkinMatrices]. Radius defines the envelope distance where a bone's influence fades to zero, FalloffPower shapes the falloff, MaxInfluences caps the bones per vertex (1-4). Geometry outside every envelope snaps to the nearest bone.

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Mesh** (MeshBuffers) | Mesh to generate weights for. Either Mesh or Points must be connected. |
| **Points** (BufferWithViews) | Point buffer to generate weights for, e.g. for [SkinPoints]. |
| **Setup** (SceneSetup Required) | Scene setup with the skeleton, e.g. from [LoadGltfScene] or [SkeletonFromPoints]. |
| **SkeletonIndex** (Int32) | Index of the skeleton in the setup. Wraps around the number of skeletons. |
| **Radius** (Single) | Distance from a bone at which its influence fades to zero. |
| **FalloffPower** (Single) | Shapes the falloff of the influence within Radius. |
| **MaxInfluences** (Int32) | Maximum number of bones influencing each vertex (1 to 4). |

## Outputs
| Name | Type |
|---|---|
| **SkinWeights** | T3.Core.DataTypes.BufferWithViews |

