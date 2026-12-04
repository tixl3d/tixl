# CustomDrawMeshChunks

*in [Lib.mesh.draw](README.md)*

Draws one chunk of a multi-chunk mesh at each point, with custom HLSL code in the pixel shader.

Works like [DrawMeshChunks]: the mesh needs chunk definitions, e.g. from [GeometryToMeshChunks] or [LoadGltfScene], and ChunkIndices selects the chunk for each point. ShaderCode replaces the pixel shading. The default code reproduces [DrawMeshChunks]. Points[pin.pointIndex] is the point a fragment belongs to, pin.chunkIndex the chunk it shows, and Chunk holds that chunk's attributes (Color, MaterialIndex, Pivot, BoundingRadius, SeedIndex, F1, F2) when the mesh carries them, e.g. from [GeometryToMeshChunks] or [LoadGltfScene]. A connected FragmentField is sampled with GetField().

See also: [CustomDrawMesh], [DrawMeshChunks]

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **GPoints** (BufferWithViews Relevant) | The points to draw the chunks at, one chunk per point. Without a connection, every chunk is drawn once at its pivot, i.e. where it was before [GeometryToMeshChunks] separated it. |
| **Mesh** (MeshBuffers Required) | — |
| **ChunkIndices** (BufferWithViews Relevant) | Optional int buffer with one chunk index per point. |
| **ShaderCode** (String) | HLSL code inserted into the pixel shader. It must assign the output color to c.<br/><br/>SetupFrag(pin) fills frag from the mesh material, ComputeShadedColor(pin) applies the Shading mode. Points[pin.pointIndex] is the point this chunk is drawn at, pin.chunkIndex the chunk, and Chunk its attributes (Chunk.Color, Chunk.MaterialIndex, Chunk.SeedIndex, ...). A, B, C, D, Offset, Biased(f), SampleGradient(f) and Image are available. |
| **A** (Single) | — |
| **B** (Single) | — |
| **C** (Single) | — |
| **D** (Single) | — |
| **Offset** (Vector3) | — |
| **GainAndBias** (Vector2) | — |
| **Gradient** (Gradient) | — |
| **Image** (Texture2D) | — |
| **FragmentField** (ShaderGraphNode) | Optional field whose color is multiplied with each fragment, evaluated at the world position.<br/><br/>Try [SphereSDF] -> [SDFToColor] -> FragmentField. |
| **Color** (Vector4) | — |
| **Shading** (Int32) | Shaded: lit with PBR using the mesh normals.<br/>Flat: lit with facet normals computed per pixel, giving a faceted look.<br/>Unlit: the base color and texture as they are, without lighting or shadows. |
| **Size** (Single) | Uniform scale of each instance. |
| **UseF1ForSize** (Boolean) | Scales each instance by the point's F1 attribute. |
| **UseStretch** (Boolean) | Stretches each instance by the point's Scale attribute.<br/><br/>Off by default: points from [GeometryToMeshChunks] with WriteSizeToScale, and particles emitted from them, carry the fragment size in Scale, which would scale each chunk by its own size. |
| **AlphaCutOff** (Single) | Fragments with an alpha below this value are discarded. 0 disables alpha testing. |
| **ShadowOffset** (Single) | Offsets the shadow lookup position along the surface normal. Helps against self-shadowing artifacts. |
| **ShadowBias** (Single) | Depth tolerance when comparing against the shadow map. Increase it to remove shadow acne, decrease it if shadows detach from objects. |
| **ShadowColor** (Vector4) | Color of shadowed areas. Alpha controls the shadow intensity. |
| **CullMode** (CullMode) | Which faces are hidden.<br/><br/>None: both sides are drawn.<br/>Front: front faces are hidden, only back faces are visible.<br/>Back: back faces are hidden (default). |
| **FillMode** (Int32) | Solid or wireframe rendering. |
| **BlendMode** (Int32) | — |
| **EnableZWrite** (Boolean) | If enabled, the mesh writes into the depth buffer so it can occlude itself and geometry drawn later. |
| **EnableZTest** (Boolean) | If enabled, fragments hidden behind already drawn geometry (according to the depth buffer) are discarded. |
| **AdditionalDefines** (String) | HLSL code inserted above the pixel shader, e.g. #defines or helper functions used by ShaderCode. |
| **ShaderTemplatePath** (String) | The shader template the code is inserted into. A copy of the default template can add vertex code or resources. |

## Outputs
| Name | Type |
|---|---|
| **Output** | T3.Core.DataTypes.Command |
| **OutShaderCode** | System.String |

