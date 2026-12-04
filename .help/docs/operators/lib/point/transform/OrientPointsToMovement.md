# OrientPointsToMovement

*in [Lib.point.transform](README.md)*

Rotates points so that their z-axis points in the direction they moved since the last frame.

Useful for instancing meshes like fish, birds or arrows on animated points. Unlike a fixed up vector, the up axis of the previous frame is carried over, so points can move in any direction without flipping around. AlignToUpVector slowly pulls them back upright.

The rotations are kept between frames, so points must not change their order. Points that don't move keep their last rotation.

AKA: velocity, direction, heading, align, look along, motion

See also: [OrientPoints], [ReorientLinePoints], [DrawMovingPoints]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Points** (BufferWithViews Required) | — |
| **Smoothing** (Single) | Blends from the previous rotation toward the movement direction each frame. 0 follows the movement immediately. |
| **UpVector** (Vector3) | The direction the up axis (y) of the points is pulled toward. |
| **AlignToUpVector** (Single) | 0 keeps the previous up axis to avoid sudden flips, but lets the roll drift. 1 always uses UpVector, which flips when moving along it. |
| **Flip** (Boolean) | Aligns the negative z-axis with the movement instead. |
| **MinMovement** (Single) | Points that move less than this distance per frame keep their rotation. |
| **JumpThreshold** (Single) | Points that move further than this per frame are treated as teleported and keep their rotation. 0 disables the check. |
| **Reset** (Boolean) | Resets the rotations to those of the input points. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.BufferWithViews |

