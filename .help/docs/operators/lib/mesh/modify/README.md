# Lib.mesh.modify

## Operators

- [**BlendMeshToPoints**](BlendMeshToPoints.md) — Blends the vertices of a mesh towards the positions, orientations and colors of a point buffer.
- [**BlendMeshVertices**](BlendMeshVertices.md) — Blends between the vertices of two meshes.
- [**CollapseVertices**](CollapseVertices.md) — Snaps mesh vertices to a grid whose cell size depends on a selection volume.
- [**ColorVerticesWithField**](ColorVerticesWithField.md) — Sets the vertex colors of a mesh by sampling a field at each vertex position.
- [**CombineMeshes**](CombineMeshes.md) — Combines all connected meshes into a single mesh.
- [**CustomFaceShader**](CustomFaceShader.md) — Manipulates mesh triangles with a short HLSL code fragment - each face gets its own unshared vertices, which allows faceting effects.
- [**CustomVertexShader**](CustomVertexShader.md) — Manipulates the vertices of a mesh with a short HLSL code fragment.
- [**DeformMesh**](DeformMesh.md) — Deforms a mesh with spherize, taper and twist effects.
- [**DisplaceMesh**](DisplaceMesh.md) — Displaces the vertices of a mesh by the colors of a texture sampled at their UV coordinates.
- [**DisplaceMeshNoise**](DisplaceMeshNoise.md) — Displaces the vertices of a mesh with 3D simplex noise.
- [**DisplaceMeshVAT**](DisplaceMeshVAT.md) — Animates a mesh with a vertex animation texture (VAT).
- [**FilterMeshFaces**](FilterMeshFaces.md) — Picks a subset of the faces of a mesh based on start index, step and count or percentage.
- [**FlipNormals**](FlipNormals.md) — Turns a mesh inside out by inverting its normals and reversing the winding order of its faces.
- [**MeshBoxProjectUV**](MeshBoxProjectUV.md) — Overwrites the UV coordinates of a mesh with a box projection.
- [**MeshFacesPoints**](MeshFacesPoints.md) — Creates points at the centers, corners or edges of the faces of a mesh.
- [**MeshProjectUV**](MeshProjectUV.md) — Overwrites the UV coordinates of a mesh with a planar projection.
- [**MoveMeshToPointLine**](MoveMeshToPointLine.md) — Bends a mesh along a line defined by points.
- [**PickMeshBuffer**](PickMeshBuffer.md) — Outputs one of the connected meshes, selected by Index.
- [**RecomputeNormals**](RecomputeNormals.md) — Recomputes smooth vertex normals and tangents from the faces of a mesh.
- [**ScatterMeshFaces**](ScatterMeshFaces.md) — Moves, rotates and shrinks the individual faces of a mesh around their centers.
- [**SelectVertices**](SelectVertices.md) — Sets the selection value of mesh vertices from a volume shape.
- [**SelectVerticesWithSDF**](SelectVerticesWithSDF.md) — Sets the selection value of mesh vertices from their distance to a signed distance field.
- [**SplitMeshVertices**](SplitMeshVertices.md) — Gives every face of a mesh its own three vertices, so faces no longer share vertices.
- [**TextureDisplaceMesh**](TextureDisplaceMesh.md) — Displaces the vertices of a mesh by a texture that is projected onto it from the front.
- [**TransformMesh**](TransformMesh.md) — Translates, rotates and scales the vertices of a mesh.
- [**TransformMeshUVs**](TransformMeshUVs.md) — Translates, rotates and scales the existing UV coordinates of a mesh.
- [**Warp2dMesh**](Warp2dMesh.md) — Warps a mesh on the XY plane by mapping a source quad onto a target quad.

---

*Auto-generated from the operator library.*
