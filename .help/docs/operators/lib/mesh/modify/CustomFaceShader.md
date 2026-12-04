# CustomFaceShader

*in [Lib.mesh.modify](README.md)*

Manipulates mesh triangles with a short HLSL code fragment - each face gets its own unshared vertices, which allows faceting effects.

Modify the prepared vertices `v1`, `v2`, `v3`; `pos1`-`pos3` keep the original positions and `faceIndex` identifies the triangle. Helpers like SampleGradient(f), Biased(f), noise and hash functions are available, and a connected Field can drive displacement or color. Explore the presets for examples.

Full documentation: https://help.tixl.app/advanced/UsingCustomShaders/

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Mesh** (MeshBuffers) | — |
| **SplitVertices** (Boolean) | Splits shared vertices with [SplitMeshVertices] before the code is applied. |
| **RecomputeNormals** (Boolean) | Recomputes the normals with [RecomputeNormals] after the code is applied. |
| **Offset** (Vector3) | — |
| **A** (Single) | — |
| **B** (Single) | — |
| **C** (Single) | — |
| **D** (Single) | — |
| **GainAndBias** (Vector2) | — |
| **Image** (Texture2D) | — |
| **Gradient** (Gradient) | — |
| **ShaderCode** (String) | HLSL code fragment applied to each element. |
| **AdditionalDefines** (String) | Additional HLSL code inserted before the main function, e.g. #define statements or helper functions. |
| **ShaderTemplate** (String) | — |
| **Field** (ShaderGraphNode) | — |

## Outputs
| Name | Type |
|---|---|
| **MeshBuffers** | T3.Core.DataTypes.MeshBuffers |
| **GeneratedCode** | System.String |

