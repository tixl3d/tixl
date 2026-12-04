# GeometryToMeshChunks

*in [Lib.geometry.convert](README.md)*

Compiles geometry parts into one mesh buffer with a chunk per part, for instancing with [DrawMeshChunks].

Vertices are stored relative to their part's pivot, so moving, rotating or scaling a pivot point transforms the whole chunk on the GPU. Points holds the pivots as CPU points (F1 and F2 set by SetF1To and SetF2To; by default 1 and the part's seed index) for further processing with CPoints ops and [UploadToGpu]; GPoints is the same list already uploaded. ChunkIndices maps each point to its chunk. WriteSizeToScale stores each fragment's size in the point Scale, e.g. as particle radius. Geometry without parts becomes a single chunk anchored at the origin.

AKA: fracture chunks, mesh parts to instances, explode on GPU

## Input Parameters
| Name (Relevancy & Type) | Description |
|---|---|
| **Geometry** (Geometry Required) | — |
| **WriteSizeToScale** (Boolean) | Writes each fragment's size (the distance of its farthest vertex from the pivot) into the point's Scale, so [ParticleSystem] forces that use the particle size treat fragments by size. With the particle system's RadiusFactor at 1, [FieldVolumeForce] and [SurfaceForce] collide at half that size, which fits irregular fragments better than the enclosing sphere.<br/><br/>When drawing the chunks at these points, keep UseStretch of [DrawMeshChunks] off, or every chunk gets scaled by its own size. |
| **SetF1To** (String) | What F1 of each chunk's point gets. <Default> keeps 1. <Index> numbers the chunks, <NormalizedIndex> runs from 0 to 1 over them, <SeedIndex> is the index of the element that generated the part (e.g. the character of a text or the Voronoi seed) and <Size> is the distance of the chunk's farthest vertex from its pivot. Any float or int attribute can be picked too: part values are used as they are, primitive, point and vertex values are averaged over the part.<br/><br/>The values are also stored in the mesh's chunk attributes, so [DrawMeshChunks] without connected points and [CustomDrawMeshChunks] (Chunk.F1) see them. |
| **SetF2To** (String) | What F2 of each chunk's point gets. <Default> keeps the part's seed index. The other options work as for Set F1 To. |

## Outputs
| Name | Type |
|---|---|
| **Buffers** | T3.Core.DataTypes.MeshBuffers |
| **Points** | T3.Core.DataTypes.StructuredList |
| **GPoints** | T3.Core.DataTypes.BufferWithViews |
| **ChunkIndices** | T3.Core.DataTypes.BufferWithViews |
| **ChunkCount** | System.Int32 |

