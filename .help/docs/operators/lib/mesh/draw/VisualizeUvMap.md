# VisualizeUvMap

*in [Lib.mesh.draw](README.md)*

Draws the UV layout of a mesh flattened over its texture to check the UV mapping.

Without a connected texture a checkerboard is used.

See also: [UVsViewer], [VisualizeMesh], [TransformMeshUVs]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Mesh** (MeshBuffers Required) | — |
| **Texture** (Texture2D) | Texture shown behind the UV layout. Defaults to a checkerboard. |
| **SwitchUV** (Boolean) | Shows TexCoord2 instead of TexCoord. |
| **Color** (Vector4) | — |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

