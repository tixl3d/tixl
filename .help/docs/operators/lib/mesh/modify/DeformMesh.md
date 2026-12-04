# DeformMesh

*in [Lib.mesh.modify](README.md)*

Deforms a mesh with spherize, taper and twist effects.

The effects are applied in that order. Smooth results require a densely subdivided mesh, e.g. a [CubeMesh] with 64 segments per axis. Normals are not updated; use [RecomputeNormals] afterwards for correct shading.

AKA: bend, spherify, twist, taper

See also: [TransformMesh], [DisplaceMesh]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Mesh** (MeshBuffers Required) | — |
| **UseVertexSelection** (Boolean) | Weights all effects by the vertex selection, e.g. from [SelectVertices]. |
| **Spherize** (Single) | Blends the vertices towards a sphere with the given Radius. 1 creates a sphere. |
| **Radius** (Single) | Radius of the spherize target sphere. |
| **Pivot** (Vector3) | Center of the spherize effect. |
| **Taper** (Single) | Overall taper amount. The scale changes linearly with the distance along TaperAxis. |
| **TaperAxis** (Int32) | Axis along which the mesh is tapered. |
| **AmountPerAxis** (Vector2) | Taper factors for the two axes perpendicular to TaperAxis. |
| **Twist** (Single) | Twist angle in degrees per unit along TwistAxis. |
| **TwistAxis** (Int32) | Axis around which the mesh is twisted. |
| **TwistPivot** (Vector3) | Origin of the twist. |
| **ShowPivots** (Boolean) | Obsolete. Has no effect. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.MeshBuffers |

