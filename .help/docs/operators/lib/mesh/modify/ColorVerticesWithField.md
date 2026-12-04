# ColorVerticesWithField

*in [Lib.mesh.modify](README.md)*

Sets the vertex colors of a mesh by sampling a field at each vertex position.

The field color is blended over the existing vertex colors, weighted by Strength and the vertex selection.

See also: [SelectVerticesWithSDF], [CustomVertexShader]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Mesh** (MeshBuffers Required) | — |
| **SdfField** (ShaderGraphNode Required) | Field whose color is sampled, e.g. [SDFToColor]. |
| **Strength** (Single) | Blend amount between the original vertex color (0) and the field color (1). Multiplied by the vertex selection. |
| **StrengthFactor** (Int32) | Currently has no effect. |

## Outputs
| Name | Type |
|---|---|
| **OutMesh** | T3.Core.DataTypes.MeshBuffers |

