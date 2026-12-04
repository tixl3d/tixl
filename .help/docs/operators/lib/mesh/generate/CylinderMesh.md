# CylinderMesh

*in [Lib.mesh.generate](README.md)*

Generates a cylinder or cone mesh with optional caps.

Height, Fill and RadiusOffset allow shapes like pie charts, ring diagrams and cones. Check the presets. It can be rendered with [DrawMesh], [DrawMeshUnlit], [DrawMeshHatched] and others, or used as a source for points with [MeshVerticesToPoints] or [PointsOnMesh].

AKA: cone, tube, pipe

Tips:
- Set CapSegments to 0 to skip drawing the caps.

See also: [NGonMesh], [TorusMesh]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Radius** (Single) | Radius of the bottom. |
| **RadiusOffset** (Single) | Added to Radius for the top. Use -Radius to create a cone. |
| **Height** (Single) | — |
| **Rows** (Int32) | Subdivisions along the height. |
| **Columns** (Int32) | Subdivisions around the circumference. |
| **CapSegments** (Int32) | Radial subdivisions of the caps. 0 removes the caps. |
| **Spin** (Single) | Rotates the geometry around its axis in degrees. |
| **Twist** (Single) | Rotates the top relative to the bottom in degrees. |
| **Fill** (Single) | Angle of the circumference in degrees. 360 is a closed cylinder, smaller values create pie segments. |
| **Center** (Vector3) | — |
| **BasePivot** (Single) | Vertical position of the pivot relative to the height. 0 places it at the bottom, 0.5 at the center. |
| **Rotation** (Vector3) | Rotation in degrees. |

## Outputs
| Name | Type |
|---|---|
| **Data** | T3.Core.DataTypes.MeshBuffers |

