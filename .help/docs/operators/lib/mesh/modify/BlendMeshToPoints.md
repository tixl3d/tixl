# BlendMeshToPoints

*in [Lib.mesh.modify](README.md)*

Blends the vertices of a mesh towards the positions, orientations and colors of a point buffer.

Useful to deform a mesh with point operators: convert it with [MeshVerticesToPoints], modify the points and blend the mesh back to them. The results are predictable only if the point count matches the vertex count.

See also: [BlendMeshVertices], [MeshVerticesToPoints]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Mesh** (MeshBuffers Required) | — |
| **Points** (BufferWithViews) | Target points, ideally one per vertex. |
| **BlendValue** (Single) | Blend factor between the mesh (0) and the points (1). For the RangeBlend modes it moves the transition along the vertex order. |
| **Scatter** (Single) | Adds random noise to the blend factor of each vertex during the transition. |
| **BlendMode** (Int32) | Blend: uses BlendValue for all vertices.<br/>UseSelectedAsWeight: uses the vertex selection.<br/>UseF1AsWeight: uses 1 - F1 of the points.<br/>UseF2AsWeight: uses F2 of the points.<br/>RangeBlend: a linear transition moving along the vertex order.<br/>RangeBlendSmooth: a smooth transition along the vertex order that loops back and forth with BlendValue. |
| **RangeWidth** (Single) | Width of the transition zone for the RangeBlend modes, relative to the vertex count. |
| **Pairing** (Int32) | How vertices are paired if the counts differ.<br/><br/>WrapAround: pairs by index.<br/>Adjust: pairs by relative position in the buffer, so both lists are spread over each other. |

## Outputs
| Name | Type |
|---|---|
| **BlendedMesh** | T3.Core.DataTypes.MeshBuffers |

