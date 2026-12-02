# SelectVerticesWithSDF

*in [Lib.mesh.modify](README.md)*

Sets the selection value of mesh vertices from their distance to a signed distance field.

The distance is mapped to a selection value with Range, Offset and Mapping, and combined with the existing selection. Needs an SDF such as [SphereSDF], [BoxSDF] or [FractalSDF]. The selection can then be used by operators with a UseVertexSelection option, e.g. [DisplaceMesh] or [TransformMesh].

See also: [SelectVertices], [SelectPointsWithSDF], [ColorVerticesWithField]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Mesh** (MeshBuffers Required) | — |
| **SdfField** (ShaderGraphNode Required) | The signed distance field used for the selection. |
| **Strength** (Single) | Blends between the existing selection (0) and the new value (1). |
| **StrengthFactor** (Int32) | Additionally weights Strength.<br/><br/>None: no extra weighting.<br/>F1 / F2: weights by the existing vertex selection. |
| **WriteTo** (Int32) | Must be set to F1 (default) to write the result into the vertex selection. Other values leave the mesh unchanged. |
| **Mode** (Int32) | How the new selection is combined with the existing one.<br/><br/>Override: replaces it.<br/>Add: adds to it.<br/>Sub: subtracts from it.<br/>Multiply: multiplies it.<br/>Invert: 1 minus the product of both. |
| **Mapping** (Int32) | How the distance is mapped to the selection.<br/><br/>Centered: the transition is centered on the field surface.<br/>FromStart: the transition starts at the field surface.<br/>PingPong: repeats back and forth with the distance.<br/>Repeat: repeats with the distance. |
| **Range** (Single) | Distance range over which the selection fades from 1 to 0. |
| **Offset** (Single) | Shifts the transition relative to the field surface. |
| **GainAndBias** (Vector2) | Shapes the transition curve. |
| **Scatter** (Single) | Random offset of the distance per vertex, relative to Range. |
| **ClampNegative** (Boolean) | Prevents the result from becoming negative. |
| **DiscardNonSelected** (Boolean) | Currently has no effect on meshes. |

## Outputs
| Name | Type |
|---|---|
| **ResultMesh** | T3.Core.DataTypes.MeshBuffers |

