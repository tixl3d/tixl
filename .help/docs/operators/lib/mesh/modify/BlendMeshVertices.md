# BlendMeshVertices

*in [Lib.mesh.modify](README.md)*

Blends between the vertices of two meshes.

Positions, normals, UVs, selection and colors are interpolated per vertex. Results are predictable only for meshes with the same vertex count and topology.

AKA: morph, blendshape

See also: [BlendMeshToPoints]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **MeshA** (MeshBuffers Required) | — |
| **MeshB** (MeshBuffers Required) | — |
| **BlendValue** (Single) | Blend factor between MeshA (0) and MeshB (1). Values outside 0..1 extrapolate in Blend mode.<br/>For the RangeBlend modes it moves the transition along the vertex order; RangeBlendSmooth loops back and forth. |
| **Scatter** (Single) | Adds random noise to the blend factor of each vertex during the transition. |
| **BlendMode** (Int32) | Blend: uses BlendValue for all vertices.<br/>UseW1AsWeight: uses the selection of MeshA.<br/>UseW2AsWeight: uses 1 - the selection of MeshB.<br/>RangeBlend: a linear transition moving along the vertex order.<br/>RangeBlendSmooth: a smooth transition along the vertex order. |
| **RangeWidth** (Single) | Width of the transition zone for the RangeBlend modes, relative to the vertex count. |
| **Pairing** (Int32) | How vertices are paired if the counts differ.<br/><br/>WrapAround: pairs by index.<br/>Adjust: pairs by relative position in the buffer, so both lists are spread over each other. |

## Outputs
| Name | Type |
|---|---|
| **BlendedMesh** | T3.Core.DataTypes.MeshBuffers |

