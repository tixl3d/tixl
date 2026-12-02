# GetPreviewState

*in [Lib.flow.context](README.md)*

Reads what the output window asks its preview to draw: a flag per overlay (wireframe, points, indices, selection, hover, normals) and the table's selected and hovered elements as small geometries.

Used inside preview ops like [_OutputPreviewGeometry]; each output window sets these from its toolbar menu. Outside an output window the flags have their defaults and the geometries are empty.

See also: [GetRenderPassState]

## Outputs
| Name | Type |
|---|---|
| **Wireframe** | System.Boolean |
| **Points** | System.Boolean |
| **PointIndices** | System.Boolean |
| **Selection** | System.Boolean |
| **Hover** | System.Boolean |
| **Normals** | System.Boolean |
| **Selected** | T3.Core.DataTypes.Geometry |
| **Hovered** | T3.Core.DataTypes.Geometry |

