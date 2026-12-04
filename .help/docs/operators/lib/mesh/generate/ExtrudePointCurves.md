# ExtrudePointCurves

*in [Lib.mesh.generate](README.md)*

Generates a mesh by sweeping a profile shape along a rail of points.

The profile points are placed in the XY plane of each rail point's orientation, so the rail points should be oriented with their z-axis pointing along the rail. The normals are taken directly from the combined orientation of rail and profile points. Use [VisualizePoints] to verify the alignment and adjust it with [TransformPoints] in point space.

AKA: sweep, loft, extrude, tube

See also: [DrawMesh]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **RailPoints** (BufferWithViews Required) | Points along which the profile is swept. |
| **ProfilePoints** (BufferWithViews Required) | Points describing the cross-section shape. |
| **Width** (Single) | Scales the profile. |
| **ScaleFactor** (Int32) | Additionally scales the profile by an attribute of the rail point.<br/><br/>None: no extra scaling.<br/>RailPoint_F1: scales by F1.<br/>RailPoint_F2: scales by F2. |
| **UseExtend** (Boolean) | Scales the profile by the rail points' Scale attribute. |
| **UVsDirection** (Boolean) | Swaps the U and V directions of the texture coordinates. |
| **UseWAsWidth** (Boolean) | Obsolete and ignored. Use ScaleFactor instead. |

## Outputs
| Name | Type |
|---|---|
| **Output2** | T3.Core.DataTypes.MeshBuffers |

