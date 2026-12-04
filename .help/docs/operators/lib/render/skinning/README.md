# Lib.render.skinning

## Operators

- [**AdditivePose**](AdditivePose.md) — Layers an additive pose on top of a base pose.
- [**BindToSkeleton**](BindToSkeleton.md) — Generates skin weights for geometry that has none, using distance-to-bone envelopes on the skeleton's rest pose.
- [**BlendPoses**](BlendPoses.md) — Blends two poses joint by joint - positions and scales linearly, orientations with slerp.
- [**OverrideJoint**](OverrideJoint.md) — Adjusts a single joint of a pose with offsets from graph inputs - e.g. to aim a head or twist a bone procedurally on top of a sampled animation.
- [**PoseFromPoints**](PoseFromPoints.md) — Converts object-space points (e.g. an animated spline read back with [ReadPointsFromGpu]) into a joint-local pose for the given skeleton.
- [**PoseToSkinMatrices**](PoseToSkinMatrices.md) — Converts a skeleton pose into a buffer of skinning matrices for [SkinMesh].
- [**RetargetPose**](RetargetPose.md) — Transfers a pose from one skeleton to another by matching joint names (case-insensitive).
- [**SampleGltfAnimation**](SampleGltfAnimation.md) — Samples an animation clip of a loaded glTF scene into a pose with one point per joint.
- [**SkeletonFromPoints**](SkeletonFromPoints.md) — Builds a skeleton from a CPU point list, e.g. a spline chain read back with [ReadPointsFromGpu].
- [**SkinMesh**](SkinMesh.md) — Deforms a mesh with skin weights and skinning matrices on the GPU.
- [**SkinPoints**](SkinPoints.md) — Deforms a point buffer with skin weights and skinning matrices - the point counterpart of [SkinMesh], so particles and point effects can ride a rig.

---

*Auto-generated from the operator library.*
