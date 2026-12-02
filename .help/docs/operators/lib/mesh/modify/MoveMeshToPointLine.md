# MoveMeshToPointLine

*in [Lib.mesh.modify](README.md)*

Bends a mesh along a line defined by points.

The X axis of the mesh is mapped along the point line, while Y and Z are placed in the plane of the interpolated point orientations. The mesh should therefore be aligned along the X axis, starting at the origin. By default the geometry is mapped to the complete range of all points.

AKA: path deform, curve deform, follow path

See also: [ExtrudePointCurves]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **InputMesh** (MeshBuffers Required) | — |
| **Points** (BufferWithViews Required) | Points describing the line. Their orientation defines how the cross-section is rotated. |
| **Range** (Single) | Scales how much of the line one unit along the mesh X axis covers. Adjust it to fit the mesh to the correct ratio. |
| **Offset** (Single) | Shifts the mesh along the line, relative to the full line length. |
| **Scale** (Single) | Scales the cross-section and the position along the line. |

## Outputs
| Name | Type |
|---|---|
| **Result** | T3.Core.DataTypes.MeshBuffers |

