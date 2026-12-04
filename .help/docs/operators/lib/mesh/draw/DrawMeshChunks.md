# DrawMeshChunks

*in [Lib.mesh.draw](README.md)*

Draws one chunk of a multi-chunk mesh at each point, with PBR shading and optional shadows.

The mesh needs chunk definitions, e.g. from [GeometryToMeshChunks] or [LoadGltfScene]. ChunkIndices selects the chunk for each point (repeated if shorter than the point list, wrapped by the chunk count); without it, point n draws chunk n. Shadows are rendered when used with [SetShadow].

See also: [DrawMeshAtPoints]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Mesh** (MeshBuffers Required) | — |
| **GPoints** (BufferWithViews Relevant) | The points to draw the chunks at, one chunk per point. Without a connection, every chunk is drawn once at its pivot, i.e. where it was before [GeometryToMeshChunks] separated it. |
| **ChunkIndices** (BufferWithViews Relevant) | Optional int buffer with one chunk index per point. |
| **Color** (Vector4) | — |
| **Shading** (Int32) | Shaded: lit with PBR using the mesh normals.<br/>Flat: lit with facet normals computed per pixel, giving a faceted look.<br/>Unlit: the base color and texture as they are, without lighting or shadows. |
| **Size** (Single) | Uniform scale of each instance. |
| **EnableZWrite** (Boolean) | If enabled, the mesh writes into the depth buffer so it can occlude itself and geometry drawn later. |
| **EnableZTest** (Boolean) | If enabled, fragments hidden behind already drawn geometry (according to the depth buffer) are discarded. |
| **BlendMode** (Int32) | — |
| **CullMode** (CullMode) | Which faces are hidden.<br/><br/>None: both sides are drawn.<br/>Front: front faces are hidden, only back faces are visible.<br/>Back: back faces are hidden (default). |
| **UseF1ForSize** (Boolean) | Scales each instance by the point's F1 attribute. |
| **AlphaCutOff** (Single) | Fragments with an alpha below this value are discarded. 0 disables alpha testing. |
| **FillMode** (Int32) | Solid or wireframe rendering. |
| **UseStretch** (Boolean) | Stretches each instance by the point's Scale attribute.<br/><br/>Off by default: points from [GeometryToMeshChunks] with WriteSizeToScale, and particles emitted from them, carry the fragment size in Scale, which would scale each chunk by its own size. |
| **UpdateDrawData** (Boolean) | Rebuilds the per-point draw records every frame. Not needed for chunk indices written on the GPU: the records are rebuilt whenever the mesh, ChunkIndices or the point count change. Kept for measuring; the rebuild costs one small compute pass. |
| **ShadowOffset** (Single) | Offsets the shadow lookup position along the surface normal. Helps against self-shadowing artifacts. |
| **ShadowBias** (Single) | Depth tolerance when comparing against the shadow map. Increase it to remove shadow acne, decrease it if shadows detach from objects. |
| **ShadowColor** (Vector4) | Color of shadowed areas. Alpha controls the shadow intensity. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |

